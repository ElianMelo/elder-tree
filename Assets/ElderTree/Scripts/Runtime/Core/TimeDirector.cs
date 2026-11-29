using UnityEngine;

namespace ElderTree
{
    /// <summary>
    /// The only writer of Time.timeScale. Pause, hit-stop and slow-motion requests are merged here so
    /// effects never fight each other.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class TimeDirector : MonoBehaviour
    {
        public static TimeDirector Instance { get; private set; }

        public bool Paused { get; private set; }
        float hitStopUntil;
        float hitStopScale = 0.03f;
        float slowMoUntil;
        float slowMoScale = 1f;
        // captured once: a stage reloaded mid slow-mo / debug freeze would otherwise read an already-scaled step
        static float baseFixedDelta = -1f;

        void Awake()
        {
            Instance = this;
            if (baseFixedDelta <= 0f) baseFixedDelta = Time.fixedDeltaTime;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
            if (baseFixedDelta > 0f) Time.fixedDeltaTime = baseFixedDelta;
        }

        public void SetPaused(bool paused)
        {
            // co-op: the others are still fighting. Menus open over a running world.
            Paused = paused && !Coop.InStage;
            Apply();
        }

        /// <summary>Freeze-frame on impact. Longer requests win; uses unscaled time.</summary>
        public static void HitStop(float seconds, float scale = 0.03f)
        {
            if (Instance == null || seconds <= 0f) return;
            float until = Time.unscaledTime + seconds;
            if (until > Instance.hitStopUntil)
            {
                Instance.hitStopUntil = until;
                Instance.hitStopScale = scale;
            }
        }

        public static void SlowMo(float seconds, float scale)
        {
            if (Instance == null || Coop.InStage) return;    // co-op: one shared world clock, no slow motion
            Instance.slowMoUntil = Time.unscaledTime + seconds;
            Instance.slowMoScale = scale;
        }

        public static bool InHitStop => Instance != null && Time.unscaledTime < Instance.hitStopUntil;

        // ------------------------------------------------------------------ F3 debug clock
        // Freeze, slow down or speed up the whole game on top of everything above. Static so it survives a stage
        // reload; the overlay resets it when it closes. Co-op shares one world clock, so it does nothing there.
        public static readonly float[] DebugSpeeds = { 0.05f, 0.1f, 0.25f, 0.5f, 0.75f, 1f, 1.5f, 2f, 3f, 4f };
        const int DebugNormal = 5;
        static int debugSpeedIndex = DebugNormal;
        static int debugStepFrames;

        public static bool DebugFrozen { get; private set; }
        public static float DebugSpeed => DebugSpeeds[debugSpeedIndex];
        public static bool DebugClockAllowed => !Coop.InStage;
        public static bool DebugClockChanged => DebugFrozen || debugSpeedIndex != DebugNormal;

        public static void DebugTogglePause() { DebugFrozen = !DebugFrozen; debugStepFrames = 0; }
        public static void DebugSlower() => debugSpeedIndex = Mathf.Max(0, debugSpeedIndex - 1);
        public static void DebugFaster() => debugSpeedIndex = Mathf.Min(DebugSpeeds.Length - 1, debugSpeedIndex + 1);
        public static void DebugNormalSpeed() => debugSpeedIndex = DebugNormal;
        /// <summary>While frozen: let exactly one frame run (at the debug speed), then freeze again.</summary>
        public static void DebugStep() { if (DebugFrozen) debugStepFrames = 1; }
        public static void DebugReset() { DebugFrozen = false; debugStepFrames = 0; debugSpeedIndex = DebugNormal; }

        void Update()
        {
            Apply();
            // a step's timeScale was set above and runs next frame; the next Update freezes again
            if (debugStepFrames > 0) debugStepFrames--;
        }

        void Apply()
        {
            float scale = 1f;
            if (Paused) scale = 0f;
            else if (Time.unscaledTime < hitStopUntil) scale = hitStopScale;
            else if (Time.unscaledTime < slowMoUntil)
            {
                // ease back to 1 over the final 30% of the slow-mo
                float remain = slowMoUntil - Time.unscaledTime;
                scale = Mathf.Lerp(1f, slowMoScale, Mathf.Clamp01(remain / 0.35f));
            }
            if (!Paused && DebugClockAllowed)
            {
                scale *= DebugSpeed;
                if (DebugFrozen && debugStepFrames <= 0) scale = 0f;
            }
            Time.timeScale = scale;
            // slow motion steps physics finer; fast-forward keeps the normal step (more steps per frame)
            Time.fixedDeltaTime = baseFixedDelta * Mathf.Clamp(scale, 0.05f, 1f);
        }
    }
}
