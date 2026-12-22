using System.Collections;
using System;
using PCTrainer;
using UnityEngine;

namespace PCTrainer.Atelier
{
    /// <summary>Stress test after power-on: the CPU temperature depends on the paste quality and the cooler. [UI]</summary>
    public class CpuThermals : MonoBehaviour
    {
        public float ambient = 30f;
        public float testDuration = 7f;
        public float maxSafe = 75f;
        [Tooltip("Optional text on the bench monitor.")]
        public TextMesh screen;

        public bool Running { get; private set; }

        void Start()
        {
            if (screen) screen.text = "PC Trainer BIOS\nEn attente...";
        }

        public void RunTest(float pasteQuality, PCPart cooler, Action<bool, float> done)
        {
            if (Running) return;
            StartCoroutine(Test(pasteQuality, cooler, done));
        }

        IEnumerator Test(float quality, PCPart cooler, Action<bool, float> done)
        {
            Running = true;
            var hud = HudController.Instance;
            float target = cooler == null ? 110f : ambient + 8f + 62f * (1f - quality);
            var rotors = cooler ? cooler.GetComponentsInChildren<Rotator>() : new Rotator[0];
            float temp = ambient;
            float t = 0f;
            Sfx.Beep();

            while (t < testDuration)
            {
                float dt = Time.deltaTime;
                t += dt;
                float load = Mathf.Clamp01(t / 1.5f);
                temp = Mathf.Lerp(temp, ambient + (target - ambient) * load, dt * 1.2f);
                foreach (var r in rotors) r.speed = Mathf.Lerp(r.speed, 1400f, dt * 2f);

                hud?.SetBar("cpu", $"Température CPU : {temp:0} °C", temp / 110f, ColorFor(temp));
                hud?.SetStat("cpu-load", $"Charge CPU : {load * 100f:0} %");
                if (screen) screen.text = $"STRESS TEST\nCPU {temp:0} °C\nCharge {load * 100f:0} %";
                if (temp > 95f) break; // thermal shutdown
                yield return null;
            }

            hud?.RemoveStat("cpu-load");
            bool ok = temp <= maxSafe;
            if (screen) screen.text = ok ? $"TEST RÉUSSI\nCPU {temp:0} °C" : $"SURCHAUFFE !\nCPU {temp:0} °C";
            if (!ok) foreach (var r in rotors) r.speed = 0f;
            Running = false;
            done?.Invoke(ok, temp);
        }

        static Color ColorFor(float temp) =>
            temp < 60f ? new Color(0.25f, 0.8f, 0.45f) : temp < 75f ? new Color(1f, 0.75f, 0.25f) : new Color(0.95f, 0.3f, 0.25f);
    }
}
