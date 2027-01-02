using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RunicRealm
{
    /// <summary>
    /// Look of the whole picture: big pixels, glow of bright things, colors; at low HP the world turns gray.
    /// Added to the camera by FloorManager. Numbers are in VisualConfig.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ScreenLook : MonoBehaviour
    {
        private const float DrainSpeed = 1.5f; // how fast the color leaves and comes back, per second

        private static readonly int DrainId = Shader.PropertyToID("_RunicDrain");
        private static readonly int PixelId = Shader.PropertyToID("_RunicPixel");
        private static readonly int UnscaledTimeId = Shader.PropertyToID("_RunicUnscaledTime");

        private FloorManager floors;
        private Floor shownFloor;
        private Health health;
        private UniversalAdditionalCameraData cameraData;
        private VolumeProfile profile;
        private Bloom bloom;
        private ColorAdjustments colors;
        private FilmGrain grain;
        private float drain;
        private Camera view;
        private CameraFollow follow;
        private UniversalRenderPipelineAsset pipeline;
        private float usualScale;
        private UpscalingFilterSelection usualFilter;

        public void Init(FloorManager floorManager)
        {
            floors = floorManager;
            view = GetComponent<Camera>();
            follow = GetComponent<CameraFollow>();
            cameraData = view.GetUniversalAdditionalCameraData();
            pipeline = UniversalRenderPipeline.asset;
            if (pipeline != null)
            {
                usualScale = pipeline.renderScale;
                usualFilter = pipeline.upscalingFilter;
            }

            // The volume is made in code: nothing to set up in the scene
            var volume = new GameObject("Screen Look").AddComponent<Volume>();
            volume.transform.SetParent(transform, false);
            volume.isGlobal = true;
            volume.priority = 10f;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            bloom = profile.Add<Bloom>();
            colors = profile.Add<ColorAdjustments>();
            grain = profile.Add<FilmGrain>();
            volume.sharedProfile = profile;
            Apply(VisualConfig.Current);
        }

        private void OnDestroy()
        {
            Shader.SetGlobalFloat(DrainId, 0f);
            Shader.SetGlobalVector(PixelId, Vector4.zero);
            if (pipeline != null)
            {
                // The asset is shared with the menus and stays changed after Play mode
                pipeline.renderScale = usualScale;
                pipeline.upscalingFilter = usualFilter;
            }
            if (profile == null) return;
            foreach (VolumeComponent component in profile.components) Destroy(component);
            Destroy(profile);
        }

        // Every frame, so the config can be tuned in Play mode; it is only a few numbers
        private void Apply(VisualConfig config)
        {
            cameraData.renderPostProcessing = config.screenEffects;
            bloom.threshold.Override(config.bloomThreshold);
            bloom.intensity.Override(config.bloom);
            bloom.scatter.Override(config.bloomSpread);
            colors.saturation.Override(config.saturation);
            colors.contrast.Override(config.contrast);
            grain.intensity.Override(config.grain);
            ApplyPixels(config);
        }

        // The battle is drawn small and enlarged without smoothing; the UI is drawn over it in full size
        private void ApplyPixels(VisualConfig config)
        {
            if (pipeline == null) return;
            int block = config.PixelBlock(view.pixelHeight);
            bool on = block > 1;
            pipeline.upscalingFilter = on ? UpscalingFilterSelection.Point : usualFilter;
            // A little more than 1 / block: the pipeline drops the fraction of the size and would lose a whole line
            pipeline.renderScale = on ? 1f / block + 0.0001f : usualScale;

            float pixel = view.orthographicSize * 2f * block / view.pixelHeight;
            // The camera stops only on whole pixels, otherwise still things would tremble when it moves
            if (follow != null) follow.PixelSize = on ? pixel : 0f;
            Shader.SetGlobalVector(PixelId, new Vector4(pixel, block, on ? config.mistTones : 0f, config.mistMix));
            VfxMaterials.SetUiPixel(block);
        }

        private void Update()
        {
            if (floors == null || floors.ViewedFloor == null) return;
            VisualConfig config = VisualConfig.Current;
            Apply(config);

            bool switched = shownFloor != floors.ViewedFloor;
            if (switched)
            {
                shownFloor = floors.ViewedFloor;
                health = shownFloor.Character.GetComponent<Health>();
            }

            float share = health.Max > 0f ? health.Current / health.Max : 1f;
            float target = Mathf.Clamp01(Mathf.InverseLerp(config.lowHealthStart, config.lowHealthFull, share));
            drain = switched ? target : Mathf.MoveTowards(drain, target, DrainSpeed * Time.unscaledDeltaTime);

            Shader.SetGlobalFloat(DrainId, drain);
            Shader.SetGlobalFloat(UnscaledTimeId, Time.unscaledTime);
            BattleFx.Get().SetLowHealth(drain);
        }
    }
}
