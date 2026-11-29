// Gamepad rumble on macOS through Apple's GameController + CoreHaptics.
// Unity's Input System can't drive Xbox/DualSense motors on macOS, so the spring level calls this instead.
// Build: Assets/_Game/Plugins/macOS/Source~/build.sh -> SpringPadHaptics.bundle (restart Unity if the old bundle was loaded).
#import <Foundation/Foundation.h>
#import <GameController/GameController.h>
#import <CoreHaptics/CoreHaptics.h>

// Controller haptics don't support advanced (dynamically adjustable) players, so each motor keeps
// one looping-length player per intensity step and swaps between them.
static const int SpringLevels = 10;

API_AVAILABLE(macos(11.0))
@interface SpringPadHapticMotor : NSObject
@property (nonatomic, strong) CHHapticEngine *engine;
@property (nonatomic, strong) NSMutableDictionary<NSNumber *, id<CHHapticPatternPlayer>> *players;
@property (nonatomic) float sharpness;
@property (nonatomic) int level;
@property (nonatomic) BOOL broken;
@end

@implementation SpringPadHapticMotor
@end

static GCController *springController;
static SpringPadHapticMotor *springLow, *springHigh;
static int springRetryCountdown;

// Without this, GameController hides controllers whenever the app isn't frontmost
// (e.g. the Unity editor while another window has focus).
__attribute__((constructor)) static void SpringHapticsLoad(void)
{
    if (@available(macOS 11.3, *)) GCController.shouldMonitorBackgroundEvents = YES;
}

API_AVAILABLE(macos(11.0))
static SpringPadHapticMotor *SpringCreateMotor(GCController *controller, GCHapticsLocality locality, float sharpness)
{
    GCDeviceHaptics *haptics = controller.haptics;
    if (!haptics) return nil;
    if (![haptics.supportedLocalities containsObject:locality]) locality = GCHapticsLocalityDefault;
    CHHapticEngine *engine = [haptics createEngineWithLocality:locality];
    if (!engine) return nil;

    SpringPadHapticMotor *motor = [SpringPadHapticMotor new];
    __weak SpringPadHapticMotor *weakMotor = motor;
    engine.stoppedHandler = ^(CHHapticEngineStoppedReason reason) { weakMotor.broken = YES; };
    engine.resetHandler = ^{ weakMotor.broken = YES; };
    if (![engine startAndReturnError:nil]) return nil;

    motor.engine = engine;
    motor.players = [NSMutableDictionary dictionary];
    motor.sharpness = sharpness;
    return motor;
}

API_AVAILABLE(macos(11.0))
static id<CHHapticPatternPlayer> SpringPlayer(SpringPadHapticMotor *motor, int level)
{
    id<CHHapticPatternPlayer> player = motor.players[@(level)];
    if (player) return player;
    CHHapticEventParameter *intensity = [[CHHapticEventParameter alloc]
        initWithParameterID:CHHapticEventParameterIDHapticIntensity value:(float)level / SpringLevels];
    CHHapticEventParameter *sharp = [[CHHapticEventParameter alloc]
        initWithParameterID:CHHapticEventParameterIDHapticSharpness value:motor.sharpness];
    CHHapticEvent *event = [[CHHapticEvent alloc] initWithEventType:CHHapticEventTypeHapticContinuous
                                                          parameters:@[intensity, sharp]
                                                        relativeTime:0
                                                            duration:30.0];
    CHHapticPattern *pattern = [[CHHapticPattern alloc] initWithEvents:@[event] parameters:@[] error:nil];
    if (!pattern) return nil;
    player = [motor.engine createPlayerWithPattern:pattern error:nil];
    if (player) motor.players[@(level)] = player;
    return player;
}

API_AVAILABLE(macos(11.0))
static BOOL SpringDrive(SpringPadHapticMotor *motor, float value)
{
    if (!motor || motor.broken) return NO;
    int level = (int)lroundf(fminf(fmaxf(value, 0.0f), 1.0f) * SpringLevels);
    if (level == motor.level) return YES;
    if (motor.level > 0) [motor.players[@(motor.level)] stopAtTime:CHHapticTimeImmediate error:nil];
    motor.level = 0;
    if (level == 0) return YES;
    id<CHHapticPatternPlayer> player = SpringPlayer(motor, level);
    if (!player || ![player startAtTime:CHHapticTimeImmediate error:nil]) return NO;
    motor.level = level;
    return YES;
}

API_AVAILABLE(macos(11.0))
static void SpringReleaseMotors(void)
{
    for (SpringPadHapticMotor *motor in @[springLow ?: [NSNull null], springHigh ?: [NSNull null]])
    {
        if ((id)motor == [NSNull null]) continue;
        SpringDrive(motor, 0);
        [motor.engine stopWithCompletionHandler:nil];
    }
    springLow = springHigh = nil;
    springController = nil;
}

// Returns 1 when a controller with haptics took the values, 0 otherwise.
int SpringHaptics_SetMotors(float low, float high)
{
    if (@available(macOS 11.0, *))
    {
        @autoreleasepool
        {
            GCController *current = GCController.current ?: GCController.controllers.firstObject;
            BOOL missing = !springLow && !springHigh;
            if (current != springController || springLow.broken || springHigh.broken || (missing && --springRetryCountdown <= 0))
            {
                SpringReleaseMotors();
                springRetryCountdown = 60;
                if (!current || !current.haptics) return 0;
                springController = current;
                // Xbox-style pads: heavy motor in the left grip, light buzz in the right one.
                springLow = SpringCreateMotor(current, GCHapticsLocalityLeftHandle, 0.15f);
                springHigh = SpringCreateMotor(current, GCHapticsLocalityRightHandle, 0.85f);
            }
            if (!springLow && !springHigh) return 0;
            BOOL lowOk = SpringDrive(springLow, low);
            BOOL highOk = SpringDrive(springHigh, high);
            return lowOk || highOk ? 1 : 0;
        }
    }
    return 0;
}

// Menu (≡ / Start) button as reported by Apple's GameController, independent of Unity's per-model button layouts.
int SpringHaptics_MenuPressed(void)
{
    if (@available(macOS 11.0, *))
    {
        @autoreleasepool
        {
            GCController *current = GCController.current ?: GCController.controllers.firstObject;
            return current.extendedGamepad.buttonMenu.isPressed ? 1 : 0;
        }
    }
    return 0;
}

void SpringHaptics_Release(void)
{
    if (@available(macOS 11.0, *))
    {
        @autoreleasepool { SpringReleaseMotors(); }
    }
}
