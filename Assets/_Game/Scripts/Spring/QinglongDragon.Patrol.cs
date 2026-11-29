using System;
using System.Collections.Generic;
using UnityEngine;

namespace TanShadow.Spring
{
    public sealed partial class QinglongDragon
    {
        [Header("Маршрут весеннего испытания")]
        public QinglongPatrolRoute patrolRoute;
        public Transform encounterPlayer;
        [Min(10f)] public float patrolHeight = 20f;
        [Min(1f)] public float patrolRollSpeed = 5.7f;
        [SerializeField, Range(.15f, 1f)] float patrolPace = 1f;
        [SerializeField, Range(1f, 4f)] float patrolFlightMultiplier = 3f;

        const float DepartureDuration = 10f, TurnDuration = 4.2f;
        const float OpeningDuration = 13f, OpeningColumn = 30f;
        const float WeaveHalfWavelength = 30f, WeaveMargin = 3f, WeaveLift = 3.5f;
        const float LoopMinRadius = 32f, LoopRadiusPerBody = .45f, LoopEase = .32f, BodySmoothPerBody = .06f;
        float TurnClearance => Mathf.Max(3.1f, bodyLength * .105f);
        float TurnInset => TurnClearance + Mathf.Max(4.5f, bodyLength * .12f);
        float PatrolFlightPace => patrolPace * patrolFlightMultiplier;
        enum PatrolPhase { Opening, Leg, Departure, Turn }

        PatrolPhase patrolPhase;
        int checkpoint, departureSequence;
        float patrolStation, patrolTime, legStart, legEnd, pawStation;
        float windupDuration, followDuration, rollDuration, ballStart, ballEnd;
        Vector3 approachStart, approachFinish, contactHead, flightStartPosition;
        Vector3 nearGate, farGate, nearForward, farForward;
        Vector3 patrolTangent;
        float orbitSign, weaveWeight;
        int weaveHalfCycles;
        readonly List<Vector3> smoothScratch = new();
        Quaternion flightStartRotation;
        bool patrolReady;
        Transform jaw;
        Quaternion jawRest;

        public bool InEncounterRetreat => patrolReady && scriptedMotion == ScriptedMotion.None && patrolPhase == PatrolPhase.Departure;
        public float ReturnSeconds => InEncounterRetreat ? DepartureDuration - patrolTime : 0f;
        public int DepartureSequence => departureSequence;
        public Vector3 HeadForward => spine != null && spine[0] ? spine[0].rotation * Quaternion.Inverse(boneOffset[0]) * Vector3.forward : transform.forward;

        void RememberEncounterStart()
        {
            flightStartPosition = transform.position;
            flightStartRotation = transform.rotation;
            foreach (var bone in GetComponentsInChildren<Transform>(true))
            {
                if (!bone.name.Equals("Jaw", StringComparison.OrdinalIgnoreCase) &&
                    !bone.name.EndsWith(":Jaw", StringComparison.OrdinalIgnoreCase)) continue;
                jaw = bone;
                jawRest = bone.localRotation;
                break;
            }
        }

        public void ResetForEncounter()
        {
            transform.SetPositionAndRotation(flightStartPosition, flightStartRotation);
            scriptedMotion = ScriptedMotion.None;
            clock = pearlYVel = 0f;
            pushCount = departureSequence = 0;
            rightPaw = true;
            lookQ = Quaternion.identity;
            if (jaw) jaw.localRotation = jawRest;
            if (animator && animator.runtimeAnimatorController)
            {
                animator.ResetTrigger(DashUpId);
                animator.ResetTrigger(DiveId);
                animator.ResetTrigger(PushRId);
                animator.ResetTrigger(PushLId);
                animator.Play(CalmState, 0, 0f);
            }
            FindPearl();
            StartPatrol();
        }

        void StartPatrol()
        {
            patrolReady = rigReady && pearlOk && patrolRoute.Ready;
            if (!patrolReady) return;
            track.Clear();
            hist.Clear();
            headU = speed = phase = 0f;
            upCur = Vector3.up;
            amp = 1f;
            dir = 1;
            checkpoint = 0;
            nearGate = patrolRoute.PearlAt(0f);
            farGate = patrolRoute.PearlAt(patrolRoute.Length);
            nearForward = patrolRoute.Forward(0f);
            farForward = patrolRoute.Forward(patrolRoute.Length);
            pearlCs = 0f;
            MovePatrolPearl(0f, false);

            patrolStation = TurnInset;
            upCur = patrolRoute.Forward(TurnInset);
            // The dragon drops in from above: the body hangs in a column over the start and the head
            // pulls out of the dive into level flight. Build that column before the first pose.
            float openingStartQ = OpeningStartDistance;
            float seedLength = bodyLength + 25f;
            int seedSteps = Mathf.CeilToInt(seedLength / 1.5f);
            for (int i = 0; i <= seedSteps; i++)
                SeedPose(DescentPoint(openingStartQ + seedLength * (1f - i / (float)seedSteps)), patrolStation);
            patrolTangent = TrackTangent(headU, 1.1f);
            speed = 0f;
            patrolPhase = PatrolPhase.Opening;
            patrolTime = 0f;
            pushArmed = pushTriggered = pushDone = false;
            nextGlance = clock + glanceSeconds.x;
            PoseBody();
        }

        float OpeningRadius => Mathf.Clamp(TurnInset - 1.5f, 8f, 16f);
        float OpeningStartDistance => Mathf.PI * .5f * OpeningRadius + OpeningColumn;

        // The point q metres before the dive ends at the start of the first leg: a quarter-circle
        // pull-out, and a vertical column above it.
        Vector3 DescentPoint(float q)
        {
            float radius = OpeningRadius, arc = Mathf.PI * .5f * radius;
            if (q <= arc)
            {
                float angle = q / radius;
                Vector3 point = FlightPoint(TurnInset - radius * Mathf.Sin(angle));
                point.y += radius * (1f - Mathf.Cos(angle));
                return point;
            }
            Vector3 top = FlightPoint(TurnInset - radius);
            top.y += radius + (q - arc);
            return top;
        }

        Vector3 OpeningPoint(float t) => DescentPoint(OpeningStartDistance * (1f - S5(t)));

        void SeedPose(Vector3 point, float station)
        {
            Append(ConfinePatrolPoint(point), station, cruiseSpeed);
            headU = track[^1].u;
            phase = headU * 2f * Mathf.PI / Wavelength(cruiseSpeed);
            hist.Add(new Hist { u = headU, phase = phase, amp = 1f, up = upCur });
        }

        Vector3 FlightPoint(float station)
        {
            var p = patrolRoute.PearlAt(station);
            p.y = Mathf.Min(p.y + patrolHeight, patrolRoute.FlightCeiling(station) - 4f);
            return p;
        }

        Vector3 InsideFlightPoint(float station, float sideFraction, float heightDelta)
        {
            Vector3 point = FlightPoint(station);
            Vector2 width = patrolRoute.FlightClearance(station);
            float room = sideFraction < 0f ? width.x : width.y;
            Vector3 side = Vector3.Cross(Vector3.up, patrolRoute.Forward(station));
            point += side * (sideFraction * room * .69f);
            point.y = Mathf.Min(point.y + heightDelta, patrolRoute.FlightCeiling(station) - 2f);
            return point;
        }

        // Serpentine flight down the canyon: the head swings from wall to wall while the
        // station advances steadily, and the body follows the same S-shaped track.
        Vector3 CruisePoint(float station, float progress)
        {
            float weight = S5(progress / .16f) * S5((1f - progress) / .16f);
            float swing = orbitSign * Mathf.Sin(Mathf.PI * weaveHalfCycles * Mathf.Clamp01((progress - .08f) / .84f));
            weaveWeight = weight;

            Vector3 point = FlightPoint(station);
            Vector2 room = patrolRoute.WeaveRoom(station);
            float reach = swing < 0f ? room.x : room.y;
            Vector3 side = Vector3.Cross(Vector3.up, patrolRoute.Forward(station));
            point += side * (swing * Mathf.Max(reach - WeaveMargin, reach * .5f) * weight);
            point.y = Mathf.Min(point.y + WeaveLift * (1f - swing * swing) * weight, patrolRoute.FlightCeiling(station) - 2f);
            return point;
        }

        static Vector3 CubicPatrol(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float u = 1f - t;
            return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
        }

        void BeginLeg()
        {
            patrolPhase = PatrolPhase.Leg;
            patrolTime = 0f;
            weaveWeight = 0f;
            int destination = checkpoint + dir;
            ballStart = pearlCs;
            ballEnd = patrolRoute.Checkpoint(destination);
            legStart = patrolStation;
            bool nextIsTurn = destination == 0 || destination == patrolRoute.CheckpointCount - 1;
            legEnd = ballEnd - (nextIsTurn ? dir * TurnInset : 0f);
            pushArmed = true;
            pushTriggered = pushDone = false;
            pushRight = (pushCount & 1) != 0;
            pushFwd = patrolRoute.Forward(ballStart) * dir;

            // At a yellow limit there is no run-up behind the ball. Approach it
            // from the side, with the spine inside the limit throughout contact.
            if (checkpoint == 0 || checkpoint == patrolRoute.CheckpointCount - 1)
                pushFwd = Quaternion.AngleAxis(pushRight ? 105f : -105f, Vector3.up) * pushFwd;

            // Align the chest for the contact pose of the imported paw animation.
            Vector3 paw = PawTarget(pearlC, pushFwd);
            Vector3 chest = paw - Quaternion.LookRotation(pushFwd, Vector3.up) * ArmFromChest(pushRight);
            approachStart = FlightPoint(legStart);
            chest.y = Mathf.Max(chest.y, pearlC.y + 3.6f);
            approachFinish = chest - pushFwd * .85f;
            contactHead = chest + pushFwd * chestArc;
            float lead = Vector3.Dot(contactHead - pearlC, patrolRoute.Forward(ballStart) * dir);
            float contactTravel = Mathf.Clamp((ballStart - legStart) * dir + lead, 2.8f, Mathf.Abs(legEnd - legStart) - 4f);
            pawStation = legStart + dir * contactTravel;
            windupDuration = Mathf.Max(PushLead + 1.25f, contactTravel / cruiseSpeed) / patrolPace;
            rollDuration = Mathf.Max(2.5f, Mathf.Abs(ballEnd - ballStart) / patrolRollSpeed) / patrolPace;
            followDuration = Mathf.Max(19f, rollDuration + .75f / patrolPace);
            orbitSign = (checkpoint + (dir > 0 ? 0 : 1)) % 2 == 0 ? 1f : -1f;
            weaveHalfCycles = Mathf.Max(2, Mathf.RoundToInt(Mathf.Abs(legEnd - pawStation) * .84f / WeaveHalfWavelength));
        }

        void StepPatrol(float dt)
        {
            float remaining = dt;
            while (remaining > .00001f)
            {
                float duration = patrolPhase switch
                {
                    PatrolPhase.Opening => OpeningDuration,
                    PatrolPhase.Departure => DepartureDuration,
                    PatrolPhase.Turn => Mathf.Max(7.5f, TurnDuration / PatrolFlightPace),
                    _ => windupDuration + followDuration
                };
                float step = Mathf.Min(remaining, duration - patrolTime);
                patrolTime += step;
                remaining -= step;
                Vector3 point;
                float low = 0f;
                if (patrolPhase == PatrolPhase.Opening)
                    point = OpeningPoint(patrolTime / duration);
                else if (patrolPhase == PatrolPhase.Leg)
                    point = LegPoint(out low);
                else if (patrolPhase == PatrolPhase.Departure)
                {
                    const float diveAt = DepartureDuration * .62f;
                    if (patrolTime - step < diveAt && patrolTime >= diveAt)
                        PlayPatrolClip(Animator.StringToHash(DiveState), .17f);
                    point = DeparturePoint(patrolTime / DepartureDuration);
                }
                else
                    point = TurnPoint(patrolRoute.Checkpoint(checkpoint), dir, patrolTime / duration, out patrolStation);
                AdvancePatrolPose(point, Mathf.Max(step, .0001f), low);
                if (patrolTime < duration - .00001f) break;
                AdvancePatrolPhase();
            }
        }

        Vector3 LegPoint(out float low)
        {
            if (!pushTriggered && patrolTime >= windupDuration - PushLead)
            {
                pushTriggered = true;
                pushClock = clock;
                PlayPatrolClip(pushRight ? PushStateRId : PushStateLId, .22f);
            }

            if (patrolTime < windupDuration)
            {
                float normal = patrolTime / windupDuration;
                patrolStation = Mathf.Lerp(legStart, pawStation, normal);
                low = S5(normal * 1.55f);
                const float glide = .78f;
                if (normal >= glide)
                    return Vector3.Lerp(approachFinish, contactHead, (normal - glide) / (1f - glide));
                Vector3 leadIn = approachStart + patrolRoute.Forward(legStart) * (dir * 1.2f);
                Vector3 pullOut = approachFinish - pushFwd * 5.5f + Vector3.up * 3.2f;
                return CubicPatrol(approachStart, leadIn, pullOut, approachFinish, normal / glide);
            }

            float elapsed = patrolTime - windupDuration;
            if (!pushDone)
            {
                pushDone = true;
                pushCount++;
                rolling = true;
                pushContact = pearlC;
                pushClock = clock - PushLead;
                lookPearlUntil = clock + 2.4f;
                pearlPushed.Invoke(pushRight);
            }
            MovePatrolPearl(Mathf.Lerp(ballStart, ballEnd, RollProgress(elapsed / rollDuration)), true);
            rolling = elapsed < rollDuration;
            if (elapsed > 1.55f) pushArmed = false;
            float progress = Mathf.Clamp01(elapsed / followDuration);
            patrolStation = Mathf.Lerp(pawStation, legEnd, progress);
            float recovery = elapsed * patrolPace;
            low = 1f - S5(recovery / 2.6f);
            Vector3 coast = contactHead + pushFwd * (3.8f * (1f - Mathf.Exp(-recovery * 6.6f / 3.8f)));
            return Vector3.Lerp(CruisePoint(patrolStation, progress), coast, low);
        }

        static float RollProgress(float time)
        {
            float t = Mathf.Clamp01(time);
            const float ramp = .16f;
            if (t < ramp) return t * t / (2f * ramp * (1f - ramp));
            if (t > 1f - ramp)
            {
                float remain = 1f - t;
                return 1f - remain * remain / (2f * ramp * (1f - ramp));
            }
            return (t - .5f * ramp) / (1f - ramp);
        }

        void MovePatrolPearl(float station, bool rotate)
        {
            Vector3 center = patrolRoute.PearlAt(station);
            Quaternion rotation = pearlT.rotation;
            Vector3 translation = center - pearlC;
            translation.y = 0f;
            if (rotate && translation.sqrMagnitude > .000001f)
                rotation = Quaternion.AngleAxis(translation.magnitude / pearlR * Mathf.Rad2Deg,
                    Vector3.Cross(Vector3.up, translation.normalized)) * rotation;
            pearlCs = station;
            pearlC = center;
            pearlT.SetPositionAndRotation(center - rotation * Vector3.Scale(pearlLocalCenter, pearlT.lossyScale), rotation);
        }

        // Take-off is one vertical loop over the canyon axis: climb ahead, pass above the rim,
        // come back down behind the red marker and level out at it. The radius never drops
        // below what the long body can bend through, and the speed ramps smoothly at both ends.
        Vector3 DeparturePoint(float t)
        {
            float station = patrolRoute.Checkpoint(checkpoint);
            float radius = Mathf.Max(LoopMinRadius, bodyLength * LoopRadiusPerBody);
            float angle = 2f * Mathf.PI * LoopDistance(t);
            Vector3 point = FlightPoint(station + dir * radius * Mathf.Sin(angle));
            point.y += radius * (1f - Mathf.Cos(angle));
            return point;
        }

        // Share of the loop covered at time t (0..1): smooth ramps up and down around a steady cruise.
        static float LoopDistance(float t)
        {
            t = Mathf.Clamp01(t);
            const float ease = LoopEase;
            const float cruise = 1f / (1f - ease);
            float edge = Mathf.Min(t, 1f - t);
            float covered = edge < ease
                ? cruise * ease * RampIntegral(edge / ease)
                : cruise * (edge - ease * .5f);
            return t <= .5f ? covered : 1f - covered;
        }

        static float RampIntegral(float x) => x * x * x * x * (2.5f - 3f * x + x * x);

        Vector3 TurnPoint(float boundary, int incoming, float t, out float station)
        {
            float angle = Mathf.PI * t;
            float curve = Mathf.Sin(angle);
            station = boundary - incoming * Mathf.Lerp(TurnInset, TurnClearance, curve);
            return InsideFlightPoint(station, incoming * curve * curve * Mathf.Cos(angle),
                Mathf.Max(5f, bodyLength * .11f) * curve * curve);
        }

        void AdvancePatrolPhase()
        {
            if (patrolPhase == PatrolPhase.Leg)
            {
                checkpoint += dir;
                patrolTime = 0f;
                if (checkpoint == 0 || checkpoint == patrolRoute.CheckpointCount - 1)
                {
                    patrolPhase = PatrolPhase.Turn;
                    return;
                }
                patrolPhase = PatrolPhase.Departure;
                departureSequence++;
                PlayPatrolClip(Animator.StringToHash(DashState), .15f);
                return;
            }

            if (patrolPhase == PatrolPhase.Turn) dir = -dir;
            PlayPatrolClip(Animator.StringToHash(CalmState), .25f);
            BeginLeg();
        }

        void PlayPatrolClip(int state, float blend)
        {
            if (animator && animator.runtimeAnimatorController && Application.isPlaying)
                animator.CrossFadeInFixedTime(state, blend, 0, 0f);
        }

        void AdvancePatrolPose(Vector3 point, float dt, float low)
        {
            float old = headU;
            Append(ConfinePatrolPoint(point), patrolStation, cruiseSpeed, low);
            headU = track[^1].u;
            speed = (headU - old) / dt;
            Vector3 tangent = TrackTangent(headU, 1.1f);
            Vector3 transported = Quaternion.FromToRotation(patrolTangent, tangent) * upCur;
            patrolTangent = tangent;
            Vector3 level = Vector3.ProjectOnPlane(Vector3.up, tangent);
            Vector3 before = TrackTangent(headU - 2.5f, 1.1f);
            float bank = Mathf.Clamp(Vector3.SignedAngle(before, tangent, Vector3.up) * 1.8f, -42f, 42f);
            float levelWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.08f, .45f, level.magnitude));
            Vector3 want = Quaternion.AngleAxis(-bank, tangent) * level;
            float correction = Vector3.SignedAngle(transported, want, tangent);
            upCur = Quaternion.AngleAxis(Mathf.Clamp(correction, -85f * dt, 85f * dt) * levelWeight, tangent) * transported;
            phase += 2f * Mathf.PI * (headU - old) / Wavelength(Mathf.Min(speed, cruiseSpeed * 2.2f));
            float energy = Mathf.Lerp(1f, .35f, Mathf.InverseLerp(cruiseSpeed, cruiseSpeed * 3f, speed)) * Mathf.Lerp(1f, .45f, weaveWeight);
            amp = Mathf.Lerp(amp, Mathf.Lerp(energy, .15f, low), 1f - Mathf.Exp(-dt * 3f));
            if (headU > old) hist.Add(new Hist { u = headU, phase = phase, amp = amp, up = upCur });
            Trim();
        }

        // Spatial low-pass of the body centreline. The window widens away from the head, so kinks in the
        // head path (push contact, take-off) are rounded off as they travel down the body instead of
        // making the chord solver hop between crossings. Nothing here depends on the frame time.
        void SmoothBodyCurve(float ds)
        {
            int n = bodyP.Count;
            smoothScratch.Clear();
            smoothScratch.AddRange(bodyP);
            float wide = Mathf.Max(2.5f, bodyLength * BodySmoothPerBody);
            for (int i = 1; i < n; i++)
            {
                float s = i * ds;
                float sigma = Mathf.Lerp(.35f, wide, S5(s / (bodyLength * .3f)));
                int reach = Mathf.CeilToInt(2f * sigma / ds);
                Vector3 sum = Vector3.zero;
                float total = 0f;
                for (int k = -reach; k <= reach; k++)
                {
                    int j = i + k;
                    Vector3 p = j < 0 ? 2f * smoothScratch[0] - smoothScratch[Mathf.Min(-j, n - 1)]
                        : j >= n ? 2f * smoothScratch[n - 1] - smoothScratch[Mathf.Max(2 * (n - 1) - j, 0)]
                        : smoothScratch[j];
                    float w = Mathf.Exp(-(k * ds) * (k * ds) / (2f * sigma * sigma));
                    sum += p * w;
                    total += w;
                }
                Vector3 smooth = ConfinePatrolPoint(sum / total);
                if (bodyLength > 35f && smooth.y < 9f)
                    smooth.y = Mathf.Max(smooth.y, patrolRoute.PearlAt(TrackCs(headU - s)).y + Mathf.SmoothStep(.1f, 2.5f, s / 8f));
                bodyP[i] = smooth;
            }
        }

        // Joint up vectors follow the spine with a bounded twist per segment.
        void ResolveBodyUps()
        {
            Vector3 previous = (J[1] - J[0]).normalized;
            Vector3 up = Vector3.ProjectOnPlane(jointUp[0], previous).normalized;
            if (up.sqrMagnitude < .01f) up = Vector3.ProjectOnPlane(upCur, previous).normalized;
            jointUp[0] = up;
            for (int i = 1; i < J.Length; i++)
            {
                float length = chord[i - 1];
                Vector3 tangent = (J[i] - J[i - 1]).normalized;
                up = Quaternion.FromToRotation(previous, tangent) * up;
                Vector3 hint = Vector3.ProjectOnPlane(jointUp[i], tangent);
                float angle = Vector3.SignedAngle(up, hint, tangent);
                float maxTwist = 10f * length;
                up = Quaternion.AngleAxis(Mathf.Clamp(angle, -maxTwist, maxTwist), tangent) * up;
                jointUp[i] = up;
                previous = tangent;
            }
        }

        Vector3 ConfinePatrolPoint(Vector3 point)
        {
            float near = Vector3.Dot(point - nearGate, nearForward);
            if (near < .025f) point += nearForward * (.025f - near);
            float far = Vector3.Dot(point - farGate, farForward);
            if (far > -.025f) point -= farForward * (far + .025f);
            return point;
        }
    }
}
