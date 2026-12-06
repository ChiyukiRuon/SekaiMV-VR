using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sekai.MVPlayer
{
    public sealed class PcvrDiagnostics : MonoBehaviour
    {
        private MVPlayerController player;
        private readonly FrameTiming[] frame = new FrameTiming[1];
        private readonly List<double> cpu = new List<double>();
        private readonly List<double> gpu = new List<double>();
        private ulong lastTimestamp;
        private float started;
        private bool sampling;

        internal void Setup(MVPlayerController owner)
        {
            player = owner;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F6) && !sampling)
            {
                cpu.Clear();
                gpu.Clear();
                started = Time.realtimeSinceStartup;
                sampling = true;
                Debug.Log("[PCVR] 开始采样 60 秒");
            }
            if (sampling)
            {
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, frame) > 0 && frame[0].frameStartTimestamp != lastTimestamp)
                {
                    lastTimestamp = frame[0].frameStartTimestamp;
                    if (frame[0].cpuFrameTime > 0) cpu.Add(frame[0].cpuFrameTime);
                    if (frame[0].gpuFrameTime > 0) gpu.Add(frame[0].gpuFrameTime);
                }
                if (Time.realtimeSinceStartup - started >= 60)
                {
                    sampling = false;
                    Debug.Log($"[PCVR] song={player.MusicId} CPU {Summary(cpu)} GPU {Summary(gpu)}");
                }
            }
        }

        private static string Summary(List<double> values)
        {
            if (values.Count == 0) return "无可用帧时间";
            values.Sort();
            return $"n={values.Count} P95={values[(int)Math.Ceiling(values.Count * .95) - 1]:F2} ms P99={values[(int)Math.Ceiling(values.Count * .99) - 1]:F2} ms";
        }

    }
}
