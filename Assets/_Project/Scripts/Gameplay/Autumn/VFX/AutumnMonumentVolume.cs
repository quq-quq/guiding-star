using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowTan.Gameplay.Autumn
{
    [DisallowMultipleComponent]
    public sealed class AutumnMonumentVolume : MonoBehaviour
    {
        [SerializeField] TextAsset densityClip;
        [SerializeField] Shader volumeShader;
        [SerializeField] Mesh volumeBox;

        static readonly int DensityA = Shader.PropertyToID("_DensityA");
        static readonly int DensityB = Shader.PropertyToID("_DensityB");
        static readonly int Blend = Shader.PropertyToID("_FrameBlend");

        MaterialPropertyBlock block;
        Texture3D[] frames;
        Material material;
        MeshRenderer renderer;
        float started, duration;

        void Awake()
        {
            if (!densityClip || !volumeShader || !volumeBox || !volumeShader.isSupported ||
                !SystemInfo.supports3DTextures || !SystemInfo.SupportsTextureFormat(TextureFormat.R8))
                return;

            try
            {
                LoadFrames();
            }
            catch (Exception error) when (error is IOException or InvalidDataException)
            {
                Debug.LogError("Could not load the monument OpenVDB sequence: " + error.Message, this);
                ReleaseFrames();
                return;
            }

            block = new MaterialPropertyBlock();
            material = new Material(volumeShader) { name = "Baihu OpenVDB Dust" };
            material.SetVector("_DustColorScale", new Vector4(1.62f, 1.48f, 1.27f, 1f));
            var box = new GameObject("Baihu dust volume");
            box.transform.SetParent(transform, false);
            box.AddComponent<MeshFilter>().sharedMesh = volumeBox;
            renderer = box.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            renderer.enabled = false;
        }

        void LoadFrames()
        {
            var data = densityClip.bytes;
            using var reader = new BinaryReader(new MemoryStream(data));
            if (reader.ReadUInt32() != 0x3147565A)
                throw new InvalidDataException("Unexpected density format.");

            int width = reader.ReadUInt16(), height = reader.ReadUInt16(), depth = reader.ReadUInt16();
            int count = reader.ReadUInt16();
            if (width is < 1 or > 128 || height is < 1 or > 128 || depth is < 1 or > 128 ||
                count is < 2 or > 64 || (long)width * height * depth * count > 32 * 1024 * 1024)
                throw new InvalidDataException("Unexpected density dimensions.");

            var offsets = new int[count + 1];
            for (int i = 0; i < offsets.Length; i++) offsets[i] = reader.ReadInt32();
            if (offsets[0] != reader.BaseStream.Position || offsets[count] != data.Length)
                throw new InvalidDataException("Invalid frame table.");
            for (int i = 0; i < count; i++)
                if (offsets[i] >= offsets[i + 1])
                    throw new InvalidDataException("Invalid frame order.");

            var voxels = new byte[width * height * depth];
            frames = new Texture3D[count];
            for (int i = 0; i < frames.Length; i++)
            {
                using var source = new MemoryStream(data, offsets[i], offsets[i + 1] - offsets[i], false);
                using var gzip = new GZipStream(source, CompressionMode.Decompress);
                for (int cursor = 0; cursor < voxels.Length;)
                {
                    int read = gzip.Read(voxels, cursor, voxels.Length - cursor);
                    if (read == 0) throw new InvalidDataException("Truncated density frame.");
                    cursor += read;
                }

                var texture = new Texture3D(width, height, depth, TextureFormat.R8, false)
                {
                    name = "Baihu dust frame " + i,
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                frames[i] = texture;
                texture.SetPixelData(voxels, 0);
                texture.Apply(false, true);
            }
        }

        public bool Impact(Vector3 ground, Vector3 raised, Vector3 outward)
        {
            if (frames == null || !isActiveAndEnabled) return false;

            var facing = Quaternion.LookRotation(outward, Vector3.up);
            Vector3 origin = new Vector3(raised.x, ground.y, raised.z) + outward * 2.4f;
            Play(origin, facing, new Vector3(30.6f, 8.7f, 28.5f), 1.65f);
            return true;
        }

        public bool Landing(Vector3 foot, Vector3 direction, float length, float width)
        {
            if (frames == null || !isActiveAndEnabled) return false;

            Play(foot + direction * (length * .56f), Quaternion.LookRotation(direction, Vector3.up),
                new Vector3(width + 27f, 11f, length + 22f), 1.95f);
            return true;
        }

        void Play(Vector3 ground, Quaternion facing, Vector3 size, float seconds)
        {
            var box = renderer.transform;
            box.SetPositionAndRotation(ground + Vector3.up * (size.y * .5f - .09f), facing);
            box.localScale = size;
            started = Time.time;
            duration = seconds;
            ApplyFrame(0f);
            renderer.enabled = true;
        }

        void LateUpdate()
        {
            if (duration <= 0f) return;

            float progress = (Time.time - started) / duration;
            if (progress >= 1f)
            {
                Stop();
                return;
            }

            ApplyFrame(progress * (frames.Length - 1));
        }

        void ApplyFrame(float frame)
        {
            int index = Mathf.Min((int)frame, frames.Length - 2);
            block.SetTexture(DensityA, frames[index]);
            block.SetTexture(DensityB, frames[index + 1]);
            block.SetFloat(Blend, frame - index);
            renderer.SetPropertyBlock(block);
        }

        public void Stop()
        {
            duration = 0f;
            if (renderer) renderer.enabled = false;
        }

        void OnDisable() => Stop();

        void ReleaseFrames()
        {
            if (frames == null) return;
            foreach (var frame in frames)
                if (frame) Destroy(frame);
            frames = null;
        }

        void OnDestroy()
        {
            ReleaseFrames();
            if (material) Destroy(material);
        }
    }
}
