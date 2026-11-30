using TanShadow.MotionMatchingLab;
using UnityEngine;
using UnityEngine.Rendering;

namespace TanShadow.Winter
{
    [DefaultExecutionOrder(800)]
    public sealed class XuanwuVfx : MonoBehaviour
    {
        [SerializeField] XuanwuEncounter encounter;
        [SerializeField] MotionLabGuardian guardian;
        [SerializeField] Camera view;
        [SerializeField] Transform weapon;
        [SerializeField] ParticleSystem powder, chunks, sparks, vapor;
        [SerializeField] Material footprintMaterial, auraMaterial, moundMaterial, trailMaterial, frostMaterial;
        [SerializeField] bool breathEnabled = true;
        [SerializeField] bool heartSteamEnabled = true;
        [SerializeField] bool frostEnabled = true;

        const int PrintCount = 32;
        const float PrintLifetime = 11f;
        const int MoundRings = 7;
        const int MoundSides = 16;
        const int SnowballCount = 12;
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int EmissionId = Shader.PropertyToID("_EmissiveColor");

        readonly MeshRenderer[] prints = new MeshRenderer[PrintCount];
        readonly float[] printEnds = new float[PrintCount];
        readonly MeshFilter[] mounds = new MeshFilter[2];
        readonly MeshRenderer[] snowballs = new MeshRenderer[SnowballCount];
        readonly float[] snowballSpeed = new float[SnowballCount];
        readonly float[] snowballRadius = new float[SnowballCount];
        float snowballAge;
        readonly Vector3[] moundVertices = new Vector3[MoundRings * (MoundSides + 1)];
        MeshRenderer rattleAura, heartAura;
        Renderer[] heartSurfaces;
        Vector3[] heartScales;
        TrailRenderer trail;
        Mesh quad;
        MaterialPropertyBlock properties;
        Material frost;
        Vector3 lastHeroPosition, lastTrailPoint;
        float leftHeight, rightHeight, leftNext, rightNext, nextBreath, nextHeartSteam;
        int nextPrint;
        bool leftDown, rightDown, wasDiving;
        float rollAge, flashUntil;
        Vector3 shakeDirection;

        XuanwuState State => encounter.State;

        void Awake()
        {
            properties = new MaterialPropertyBlock();
            quad = BuildQuad();
            for (int i = 0; i < prints.Length; i++)
            {
                prints[i] = Surface("Snow footprint", quad, footprintMaterial);
                prints[i].enabled = false;
            }

            for (int i = 0; i < mounds.Length; i++)
            {
                var mesh = BuildMound();
                var surface = Surface("Moving snow bank", mesh, moundMaterial);
                mounds[i] = surface.GetComponent<MeshFilter>();
                surface.enabled = false;
            }
            var chunkRenderer = chunks.GetComponent<ParticleSystemRenderer>();
            for (int i = 0; i < snowballs.Length; i++)
            {
                snowballs[i] = Surface("Rolling snow clump", chunkRenderer.mesh, chunkRenderer.sharedMaterial);
                snowballs[i].enabled = false;
            }

            rattleAura = Surface("Rattle halo", quad, auraMaterial);
            heartAura = Surface("Heart halo", quad, auraMaterial);
            rattleAura.enabled = heartAura.enabled = false;
            heartSurfaces = encounter.heart != null
                ? encounter.heart.GetComponentsInChildren<Renderer>()
                : System.Array.Empty<Renderer>();
            heartScales = new Vector3[heartSurfaces.Length];
            for (int i = 0; i < heartScales.Length; i++)
                heartScales[i] = heartSurfaces[i].transform.localScale;

            if (weapon != null && trailMaterial != null)
            {
                var go = new GameObject("Winter weapon trail");
                go.transform.SetParent(transform, true);
                go.transform.position = weapon.position;
                trail = go.AddComponent<TrailRenderer>();
                trail.sharedMaterial = trailMaterial;
                trail.shadowCastingMode = ShadowCastingMode.Off;
                trail.receiveShadows = false;
                trail.time = .062f;
                trail.widthMultiplier = .065f;
                trail.minVertexDistance = .025f;
                trail.numCapVertices = 2;
                trail.widthCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
                trail.startColor = new Color(.83f, .93f, 1f, .80f);
                trail.endColor = new Color(.50f, .73f, 1f, 0f);
                trail.emitting = false;
                lastTrailPoint = weapon.position;
            }
            if (frostMaterial != null) frost = new Material(frostMaterial);
        }

        void OnEnable()
        {
            if (encounter == null) return;
            encounter.RattleStruck += RattleHit;
            encounter.StateChanged += StateChanged;
            encounter.EncounterReset += ClearEffects;
        }

        void OnDisable()
        {
            if (encounter == null) return;
            encounter.RattleStruck -= RattleHit;
            encounter.StateChanged -= StateChanged;
            encounter.EncounterReset -= ClearEffects;
            ClearEffects();
        }

        void OnDestroy()
        {
            foreach (var mound in mounds)
                if (mound != null) Destroy(mound.sharedMesh);
            if (quad != null) Destroy(quad);
            if (frost != null) Destroy(frost);
        }

        void ClearEffects()
        {
            foreach (var mark in prints)
                if (mark != null) mark.enabled = false;
            SetMounds(false);
            foreach (var ball in snowballs)
                if (ball != null) ball.enabled = false;
            if (rattleAura != null) rattleAura.enabled = false;
            if (heartAura != null) heartAura.enabled = false;
            for (int i = 0; i < heartScales.Length; i++)
                if (heartSurfaces[i] != null) heartSurfaces[i].transform.localScale = heartScales[i];
            if (trail != null) { trail.emitting = false; trail.Clear(); }
            if (powder != null) powder.Clear();
            if (chunks != null) chunks.Clear();
            if (sparks != null) sparks.Clear();
            if (vapor != null) vapor.Clear();
            rollAge = flashUntil = leftNext = rightNext = 0f;
            nextBreath = nextHeartSteam = Time.time + 1.2f;
            leftHeight = rightHeight = float.PositiveInfinity;
            leftDown = rightDown = wasDiving = false;
        }

        void StateChanged(XuanwuState state)
        {
            if (state == XuanwuState.HeroDown || state == XuanwuState.Defeated)
            {
                ClearEffects();
                return;
            }
            if (state == XuanwuState.Rocking)
            {
                rollAge = 0f;
                var p = guardian.transform.position;
                shakeDirection = Vector3.Cross(Vector3.up, Downhill(p));
                ReleaseSnowballs(p);
            }
        }

        public void ShedFromRidge(Vector3 position, Vector3 heading)
        {
            if ((view.transform.position - position).sqrMagnitude > 75f * 75f)
                return;
            Emit(powder, position, -heading * 1.5f + Vector3.up, 5, 1.7f, .45f, 1.15f, .9f, new Color(.77f, .88f, 1f, .34f));
            Emit(chunks, position, -heading + Vector3.up, 2, 1f, .11f, .27f, 1.2f, Color.white);
        }

        public void SnakeEmerged(Vector3 position, Vector3 heading)
        {
            Emit(powder, position + Vector3.up * .26f, heading * 4f + Vector3.up * 3.6f, 24, 7.5f, .82f, 2.5f, .95f,
                new Color(.79f, .90f, 1f, .45f));
            Emit(chunks, position + Vector3.up * .45f, heading * 5f + Vector3.up * 6f, 12, 4.6f, .16f, .53f, 1.15f, Color.white);
        }

        public void Rebound(Vector3 point, Vector3 direction)
        {
            Emit(sparks, point, direction * 3.8f + Vector3.up, 9, 3.1f, .09f, .29f, .36f,
                new Color(.82f, .93f, 1f, .92f));
        }

        void RattleHit(int hits)
        {
            Vector3 position = encounter.snake.RattlePosition;
            Vector3 away = (position - guardian.transform.position).normalized;
            Emit(sparks, position, away * 3.4f + Vector3.up * 2.5f, 13, 5.8f, .075f, .25f, .46f,
                new Color(1f, .17f, .24f, .96f));
            flashUntil = Time.time + .24f;
        }

        void ReleaseSnowballs(Vector3 near)
        {
            snowballAge = 0f;
            Vector3 downhill = Downhill(near);
            Vector3 lateral = Vector3.Cross(Vector3.up, downhill);
            for (int i = 0; i < snowballs.Length; i++)
            {
                float offset = (i % 3 - 1) * 4.3f + Random.Range(-1.2f, 1.2f);
                Vector3 p = near + lateral * offset - downhill * Random.Range(4f, 15f);
                var ball = snowballs[i];
                snowballRadius[i] = Random.Range(.15f, .39f);
                snowballSpeed[i] = Random.Range(2.6f, 5.0f);
                p.y = encounter.snake.Ground(p) + snowballRadius[i];
                ball.transform.SetPositionAndRotation(p, Random.rotation);
                ball.transform.localScale = Vector3.one * (2f * snowballRadius[i]);
                ball.enabled = true;
                Vector3 direction = Downhill(p);
                Emit(powder, p, direction * 2f + Vector3.up * .4f, 2, .8f, .35f, .7f, .7f,
                    new Color(.75f, .86f, 1f, .27f));
            }
        }

        void UpdateSnowballs()
        {
            snowballAge += Time.deltaTime;
            float scale = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.1f, 2.1f, snowballAge));
            for (int i = 0; i < snowballs.Length; i++)
            {
                var ball = snowballs[i];
                if (!ball.enabled) continue;
                if (scale <= 0f) { ball.enabled = false; continue; }
                float radius = snowballRadius[i] * scale;
                Vector3 point = ball.transform.position;
                Vector3 direction = Downhill(point);
                float step = (snowballSpeed[i] + snowballAge) * Time.deltaTime;
                point += direction * step;
                point.y = encounter.snake.Ground(point) + radius;
                ball.transform.position = point;
                ball.transform.localScale = Vector3.one * (2f * radius);
                if (direction.sqrMagnitude > .01f)
                    ball.transform.Rotate(Vector3.Cross(Vector3.up, direction), step * Mathf.Rad2Deg / snowballRadius[i], Space.World);
            }
        }

        Vector3 Downhill(Vector3 p)
        {
            var snake = encounter.snake;
            Vector3 gradient = new Vector3(snake.Ground(p - Vector3.right) - snake.Ground(p + Vector3.right), 0f,
                snake.Ground(p - Vector3.forward) - snake.Ground(p + Vector3.forward));
            if (gradient.sqrMagnitude < .0025f)
            {
                gradient = p - encounter.shellCenter.position;
                gradient.y = 0f;
            }
            return gradient.normalized;
        }

        void LateUpdate()
        {
            if (encounter == null || guardian == null || view == null || !guardian.Ready ||
                State == XuanwuState.HeroDown || State == XuanwuState.Defeated)
                return;

            Vector3 p = guardian.transform.position;
            if ((p - lastHeroPosition).sqrMagnitude > 16f && trail != null)
            {
                trail.Clear();
                lastTrailPoint = weapon.position;
            }
            lastHeroPosition = p;

            if (Time.deltaTime > 0f && guardian.GroundStride)
            {
                UpdateFoot(guardian.LeftToe, false, ref leftHeight, ref leftDown, ref leftNext);
                UpdateFoot(guardian.RightToe, true, ref rightHeight, ref rightDown, ref rightNext);
            }
            else leftHeight = rightHeight = float.PositiveInfinity;

            bool diving = guardian.IsDiving;
            if (diving && !wasDiving && SnowAt(p + Vector3.up * .3f, 1.1f, out var landing))
                Emit(powder, landing.point + landing.normal * .09f, -guardian.transform.forward * 1.7f + landing.normal * 1.25f,
                    11, 1.2f, .24f, .55f, .63f, new Color(.79f, .89f, 1f, .42f));
            wasDiving = diving;
            FadePrints();
            UpdateTrail();
            UpdateMounds();
            UpdateSnowballs();
            UpdateTargets();
            UpdateVapor();

            // The orbit script rewrites the camera transform before this effect each frame.
            if (State == XuanwuState.Rocking)
            {
                rollAge += Time.deltaTime;
                float length = encounter.tuning.rockDuration;
                float envelope = Mathf.SmoothStep(0f, 1f, rollAge / .28f) *
                    Mathf.SmoothStep(0f, 1f, (length - rollAge) / .44f);
                float side = Mathf.Sign(Vector3.Dot(view.transform.right, shakeDirection));
                float rock = Mathf.Sin(rollAge * (2f * Mathf.PI / 1.5f)) * envelope * side;
                view.transform.Rotate(0f, 0f, -2.9f * rock, Space.Self);
                view.transform.position += shakeDirection * (.036f * rock);
            }
        }

        void UpdateFoot(Transform foot, bool right, ref float previous, ref bool planted, ref float allowed)
        {
            if (foot == null || !SnowAt(foot.position + Vector3.up * .27f, .62f, out var hit))
            {
                previous = float.PositiveInfinity;
                planted = false;
                return;
            }
            float height = foot.position.y - hit.point.y;
            if (height >= .115f) planted = false;
            if (!planted && height <= .063f && height <= previous + .009f && Time.time >= allowed)
            {
                planted = true;
                allowed = Time.time + .25f;
                PlaceFootprint(hit, right);
                Vector3 direction = -guardian.transform.forward;
                Emit(powder, hit.point + hit.normal * .085f, direction * .78f + hit.normal * .5f, 6, .6f, .11f, .26f, .48f,
                    new Color(.83f, .92f, 1f, .44f));
                Emit(chunks, hit.point + hit.normal * .09f, direction * .7f + hit.normal * .85f, 2, .42f, .045f, .085f, .49f, Color.white);
            }
            previous = height;
        }

        bool SnowAt(Vector3 start, float distance, out RaycastHit hit)
        {
            if (!Physics.Raycast(start, Vector3.down, out hit, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                hit.normal.y < .78f || !(hit.collider is TerrainCollider collider))
                return false;
            var terrain = collider.GetComponent<Terrain>();
            if (terrain == null) return false;
            var data = terrain.terrainData;
            Vector3 uv = hit.point - terrain.GetPosition();
            int x = Mathf.Clamp((int)(uv.x / data.size.x * data.alphamapWidth), 0, data.alphamapWidth - 1);
            int z = Mathf.Clamp((int)(uv.z / data.size.z * data.alphamapHeight), 0, data.alphamapHeight - 1);
            var mixture = data.GetAlphamaps(x, z, 1, 1);
            // The active winter tiles have powder and packed snow followed by exposed slate.
            return mixture.GetLength(2) >= 3 && mixture[0, 0, 0] + mixture[0, 0, 1] > .63f;
        }

        void PlaceFootprint(RaycastHit hit, bool right)
        {
            int i = nextPrint;
            nextPrint = (i + 1) % prints.Length;
            Vector3 forward = Vector3.ProjectOnPlane(guardian.transform.forward, hit.normal).normalized;
            var mark = prints[i];
            mark.transform.SetPositionAndRotation(hit.point + hit.normal * .012f, Quaternion.LookRotation(hit.normal, forward));
            mark.transform.localScale = new Vector3(right ? -.19f : .19f, .33f, 1f);
            mark.enabled = true;
            printEnds[i] = Time.time + PrintLifetime;
            Tint(mark, new Color(.69f, .77f, .84f, .57f));
        }

        void FadePrints()
        {
            for (int i = 0; i < prints.Length; i++)
            {
                if (!prints[i].enabled) continue;
                float remaining = printEnds[i] - Time.time;
                if (remaining <= 0f) prints[i].enabled = false;
                else if (remaining < 3.7f)
                    Tint(prints[i], new Color(.69f, .77f, .84f, .57f * Mathf.SmoothStep(0f, 1f, remaining / 3.7f)));
            }
        }

        void UpdateTrail()
        {
            if (trail == null) return;
            Vector3 point = weapon.position;
            if ((point - lastTrailPoint).sqrMagnitude > .80f * .80f)
                trail.Clear();
            trail.transform.position = point;
            if (guardian.IsSlashing && !trail.emitting) trail.Clear();
            trail.emitting = guardian.IsSlashing;
            lastTrailPoint = point;
        }

        void UpdateMounds()
        {
            bool moving = State == XuanwuState.Burrowing || State == XuanwuState.StrikeTelegraph || State == XuanwuState.PassBy;
            var snake = encounter.snake;
            for (int i = 0; i < mounds.Length; i++)
            {
                Vector3 p = i == 0 ? snake.HeadGround : snake.JointPosition(2);
                var marker = mounds[i].GetComponent<MeshRenderer>();
                if (moving) p.y = snake.Ground(p);
                bool nearby = moving && (view.transform.position - p).sqrMagnitude < 90f * 90f;
                marker.enabled = nearby;
                if (!nearby) continue;
                Quaternion along = Quaternion.LookRotation(snake.Heading);
                mounds[i].transform.position = p;
                for (int ring = 0; ring < MoundRings; ring++)
                {
                    float r = ring / (float)(MoundRings - 1);
                    for (int j = 0; j <= MoundSides; j++)
                    {
                        float a = j * (2f * Mathf.PI / MoundSides);
                        Vector3 local = along * new Vector3(Mathf.Cos(a) * r * (i == 0 ? 2.55f : 2.3f), 0f, Mathf.Sin(a) * r * 4.1f);
                        local.y = snake.Ground(p + local) - p.y + .035f + .38f * Mathf.Pow(1f - r * r, 2f);
                        moundVertices[ring * (MoundSides + 1) + j] = local;
                    }
                }
                var mesh = mounds[i].sharedMesh;
                mesh.vertices = moundVertices;
                mesh.RecalculateBounds();
            }
        }

        void SetMounds(bool visible)
        {
            foreach (var mound in mounds)
                if (mound != null) mound.GetComponent<MeshRenderer>().enabled = visible;
        }

        void UpdateTargets()
        {
            float flash = Mathf.Clamp01((flashUntil - Time.time) / .24f);
            bool exposed = State == XuanwuState.TailExposed || flash > 0f;
            rattleAura.enabled = exposed;
            if (exposed)
            {
                float pulse = .5f + .5f * Mathf.Sin(Time.time * 5.1f);
                Billboard(rattleAura, encounter.snake.RattlePosition, (4f + .32f * pulse) * (1f + flash * .33f),
                    new Color(1f, .055f + .16f * flash, .10f, .20f + .11f * pulse + .48f * flash));
            }

            bool heartVisible = encounter.heart != null && encounter.heart.gameObject.activeInHierarchy;
            heartAura.enabled = heartVisible;
            if (!heartVisible)
                return;
            float beat = encounter.TurtlePhase && encounter.heartGlow != null ? encounter.heartGlow.Beat : 0f;
            float scale = 1f + .045f * beat;
            Color emission = encounter.tuning.heartColor * (encounter.tuning.heartEmissionNits * (.68f + .69f * beat));
            for (int i = 0; i < heartScales.Length; i++)
            {
                var surface = heartSurfaces[i];
                if (surface == null) continue;
                surface.transform.localScale = heartScales[i] * scale;
                if (surface.sharedMaterial == null || !surface.sharedMaterial.HasProperty(EmissionId)) continue;
                surface.GetPropertyBlock(properties);
                properties.SetColor(EmissionId, emission);
                surface.SetPropertyBlock(properties);
            }
            Billboard(heartAura, encounter.heart.position + Vector3.up * .9f, 19f + beat * 1.7f,
                new Color(1f, .04f, .10f, .13f + .16f * beat));
        }

        void UpdateVapor()
        {
            if (breathEnabled && Time.time >= nextBreath)
            {
                nextBreath = Time.time + Random.Range(2.4f, 3.7f);
                var body = guardian.transform;
                Emit(vapor, body.position + body.forward * .26f + Vector3.up * 1.58f,
                    body.forward * .50f + Vector3.up * .19f - Vector3.right * .19f, 3, .12f, .13f, .23f, .65f,
                    new Color(.75f, .88f, 1f, .29f));
            }
            if (heartSteamEnabled && heartAura.enabled && Time.time >= nextHeartSteam &&
                (view.transform.position - encounter.heart.position).sqrMagnitude < 70f * 70f)
            {
                nextHeartSteam = Time.time + Random.Range(.9f, 1.6f);
                Emit(vapor, encounter.heart.position + Random.insideUnitSphere * 3f, new Vector3(-.7f, 1.65f, .18f),
                    4, .35f, 1.15f, 2.9f, 2.2f, new Color(.8f, .90f, 1f, .19f));
            }
        }

        void OnGUI()
        {
            if (!frostEnabled || frost == null || encounter == null || encounter.weather == null || Event.current.type != EventType.Repaint)
                return;
            float amount = encounter.weather.Storm;
            if (amount < .1f) return;
            frost.SetFloat("_Strength", amount * .47f);
            Graphics.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture, frost);
        }

        static void Emit(ParticleSystem system, Vector3 point, Vector3 velocity, int count, float spread,
            float sizeMin, float sizeMax, float life, Color color)
        {
            if (system == null) return;
            for (int i = 0; i < count; i++)
            {
                var particle = new ParticleSystem.EmitParams
                {
                    position = point + Random.insideUnitSphere * (sizeMin * .62f),
                    velocity = velocity + Random.insideUnitSphere * spread,
                    startSize = Random.Range(sizeMin, sizeMax),
                    startLifetime = life * Random.Range(.74f, 1.27f),
                    startColor = color,
                    rotation = Random.Range(0f, 360f)
                };
                system.Emit(particle, 1);
            }
        }

        void Billboard(MeshRenderer surface, Vector3 center, float size, Color color)
        {
            surface.transform.SetPositionAndRotation(center, view.transform.rotation);
            surface.transform.localScale = Vector3.one * size;
            Tint(surface, color);
        }

        void Tint(Renderer surface, Color tint)
        {
            properties.Clear();
            properties.SetColor(ColorId, tint);
            surface.SetPropertyBlock(properties);
        }

        MeshRenderer Surface(string label, Mesh mesh, Material material)
        {
            var go = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var surface = go.GetComponent<MeshRenderer>();
            surface.sharedMaterial = material;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
            surface.lightProbeUsage = LightProbeUsage.Off;
            surface.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return surface;
        }

        static Mesh BuildQuad()
        {
            var mesh = new Mesh { name = "Winter effects quad" };
            mesh.vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f), new Vector3(.5f, -.5f) };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh BuildMound()
        {
            int columns = MoundSides + 1;
            var mesh = new Mesh { name = "Conforming snow mound" };
            mesh.MarkDynamic();
            var vertices = new Vector3[MoundRings * columns];
            var colors = new Color[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var indices = new int[(MoundRings - 1) * MoundSides * 6];
            for (int ring = 0; ring < MoundRings; ring++)
            for (int j = 0; j < columns; j++)
            {
                int i = ring * columns + j;
                float r = ring / (float)(MoundRings - 1);
                float a = j * (2f * Mathf.PI / MoundSides);
                uv[i] = new Vector2(.5f + Mathf.Cos(a) * r * .5f, .5f + Mathf.Sin(a) * r * .5f);
                colors[i] = Color.Lerp(new Color(.84f, .95f, 1f, .62f), new Color(.62f, .81f, .96f, 0f), r * r);
                if (ring == MoundRings - 1 || j == MoundSides) continue;
                int k = (ring * MoundSides + j) * 6;
                indices[k] = i; indices[k + 1] = i + columns; indices[k + 2] = i + 1;
                indices[k + 3] = i + 1; indices[k + 4] = i + columns; indices[k + 5] = i + columns + 1;
            }
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.uv = uv;
            mesh.triangles = indices;
            return mesh;
        }
    }
}
