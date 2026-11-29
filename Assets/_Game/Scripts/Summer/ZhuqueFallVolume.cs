using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;

namespace TanShadow.Summer
{
    // Plays baked OpenVDB density in Unity's XZ ground plane.
    sealed class ZhuqueFallVolume
    {
        static readonly int FrameAId = Shader.PropertyToID("_DensityA");
        static readonly int FrameBId = Shader.PropertyToID("_DensityB");
        static readonly int FrameBlendId = Shader.PropertyToID("_FrameBlend");
        static readonly int FireId = Shader.PropertyToID("_Fire");
        static readonly int FirePositionId = Shader.PropertyToID("_FirePosition");

        readonly byte[] clip;
        readonly int[] offsets;
        readonly byte[] voxels;
        readonly GameObject root;
        readonly Material material;
        Texture3D frameA, frameB;
        int currentFrame = -1;
        float elapsed, duration, fire;
        Vector3 firePosition;

        public ZhuqueFallVolume(TextAsset source, Shader shader, Transform parent)
        {
            clip = source.bytes;
            using (var reader = new BinaryReader(new MemoryStream(clip)))
            {
                if (reader.ReadUInt32() != 0x3147565A) // ZVG1
                    throw new InvalidDataException("Invalid Zhuque VDB sequence.");
                int width = reader.ReadUInt16(), height = reader.ReadUInt16(), depth = reader.ReadUInt16();
                int frames = reader.ReadUInt16();
                if (width == 0 || height == 0 || depth == 0 || frames < 2 || frames > 300)
                    throw new InvalidDataException("Invalid Zhuque VDB sequence dimensions.");
                voxels = new byte[checked(width * height * depth)];
                offsets = new int[frames + 1];
                for (int i = 0; i < offsets.Length; i++) offsets[i] = reader.ReadInt32();
                if (offsets[0] != reader.BaseStream.Position || offsets[frames] != clip.Length)
                    throw new InvalidDataException("Invalid Zhuque VDB sequence offsets.");
                for (int i = 0; i < frames; i++)
                    if (offsets[i + 1] <= offsets[i])
                        throw new InvalidDataException("Invalid Zhuque VDB frame range.");

                frameA = MakeTexture(width, height, depth);
                frameB = MakeTexture(width, height, depth);
            }

            material = new Material(shader) { name = "Zhuque impact dust volume" };
            root = GameObject.CreatePrimitive(PrimitiveType.Cube);
            root.name = "SU-07 Zhuque impact dust (OpenVDB)";
            root.SetActive(false);
            root.transform.SetParent(parent, false);
            var collider = root.GetComponent<Collider>();
            if (collider != null) UnityEngine.Object.Destroy(collider);
            var renderer = root.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        static Texture3D MakeTexture(int width, int height, int depth) =>
            new Texture3D(width, height, depth, TextureFormat.R8, false)
            {
                name = "Zhuque VDB density",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

        void Upload(Texture3D texture, int frame)
        {
            using (var stream = new MemoryStream(clip, offsets[frame], offsets[frame + 1] - offsets[frame]))
            using (var gzip = new GZipStream(stream, CompressionMode.Decompress))
            {
                int consumed = 0;
                while (consumed < voxels.Length)
                {
                    int count = gzip.Read(voxels, consumed, voxels.Length - consumed);
                    if (count == 0) throw new InvalidDataException("Incomplete Zhuque density frame.");
                    consumed += count;
                }
            }
            texture.SetPixelData(voxels, 0);
            texture.Apply(false, false);
        }

        public void Play(Vector3 impact, Vector3 size, float seconds)
        {
            root.transform.SetPositionAndRotation(impact + Vector3.up * (size.y * 0.5f - 0.15f), Quaternion.identity);
            root.transform.localScale = size;
            elapsed = 0f;
            duration = seconds;
            fire = 0f;
            currentFrame = -1;
            SetFrame(0f);
            material.SetFloat(FireId, 0f);
            root.SetActive(true);
        }

        public void Ignite(Vector3 position)
        {
            firePosition = position;
            fire = 1f;
        }

        public void Tick(float dt)
        {
            if (!root.activeSelf) return;
            elapsed += dt;
            if (elapsed >= duration)
            {
                Stop();
                return;
            }

            SetFrame(elapsed / duration * (offsets.Length - 2));
            if (fire <= 0f) return;
            material.SetVector(FirePositionId, root.transform.InverseTransformPoint(firePosition) + Vector3.one * 0.5f);
            material.SetFloat(FireId, fire);
            fire = Mathf.Max(0f, fire - dt / 0.8f);
            if (fire <= 0f) material.SetFloat(FireId, 0f);
        }

        void SetFrame(float frame)
        {
            int index = Mathf.Min((int)frame, offsets.Length - 3);
            if (index != currentFrame)
            {
                if (currentFrame >= 0 && index == currentFrame + 1)
                    (frameA, frameB) = (frameB, frameA);
                else
                    Upload(frameA, index);
                Upload(frameB, index + 1);
                material.SetTexture(FrameAId, frameA);
                material.SetTexture(FrameBId, frameB);
                currentFrame = index;
            }
            material.SetFloat(FrameBlendId, frame - index);
        }

        public void Stop() => root.SetActive(false);

        public void Dispose()
        {
            UnityEngine.Object.Destroy(root);
            UnityEngine.Object.Destroy(material);
            UnityEngine.Object.Destroy(frameA);
            UnityEngine.Object.Destroy(frameB);
        }
    }
}
