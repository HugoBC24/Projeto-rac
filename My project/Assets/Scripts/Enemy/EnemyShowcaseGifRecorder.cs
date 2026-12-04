using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ProjectRac.Enemy
{
    /// <summary>
    /// Placed ONLY in EnemyShowcase.unity. When triggered via StartRecordingAll(),
    /// captures real consecutive Play Mode frames (WaitForEndOfFrame) so Unity's
    /// Animator + SkinnedMeshRenderer evaluate naturally on every frame.
    /// </summary>
    public class EnemyShowcaseGifRecorder : MonoBehaviour
    {
        [Serializable]
        public struct CaptureShot
        {
            public string shotName;
            public Vector3 cameraPosition;
            public Vector3 lookTarget;
            public float durationSeconds;
            public int width;
            public int height;
        }

        [SerializeField] private Camera captureCamera;
        [SerializeField] private CaptureShot[] shots;

        public bool IsRecording { get; private set; }
        public bool IsFinished { get; private set; }
        public string LastSummary { get; private set; } = "";

        public void Configure(Camera cam, CaptureShot[] captureShots)
        {
            captureCamera = cam;
            shots = captureShots;
        }

        public void StartRecordingAll(string outputRootDir, int fps = 15)
        {
            if (IsRecording) return;
            StartCoroutine(RecordAllRoutine(outputRootDir, Mathf.Max(8, fps)));
        }

        private IEnumerator RecordAllRoutine(string outputRootDir, int fps)
        {
            IsRecording = true;
            IsFinished = false;
            LastSummary = "";

            if (captureCamera == null) captureCamera = GetComponent<Camera>() ?? Camera.main;
            Directory.CreateDirectory(outputRootDir);

            int prevCaptureFramerate = Time.captureFramerate;
            Time.captureFramerate = fps;

            var report = new List<string>();

            // Wait 3 real frames so all Animators enter their default looping states cleanly
            for (int w = 0; w < 3; w++) yield return new WaitForEndOfFrame();

            if (shots != null && captureCamera != null)
            {
                for (int s = 0; s < shots.Length; s++)
                {
                    CaptureShot shot = shots[s];
                    string dir = Path.Combine(outputRootDir, shot.shotName);
                    if (Directory.Exists(dir)) Directory.Delete(dir, true);
                    Directory.CreateDirectory(dir);

                    captureCamera.transform.position = shot.cameraPosition;
                    captureCamera.transform.LookAt(shot.lookTarget);

                    int w = shot.width > 0 ? shot.width : 640;
                    int h = shot.height > 0 ? shot.height : 480;
                    int frames = Mathf.Clamp(Mathf.RoundToInt(shot.durationSeconds * fps), 16, 48);

                    var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
                    var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                    Color32[] firstPixels = null;
                    float maxMotion = 0f;

                    // Let 1 frame settle after moving camera
                    yield return new WaitForEndOfFrame();

                    for (int f = 0; f < frames; f++)
                    {
                        yield return new WaitForEndOfFrame();

                        RenderTexture prevTarget = captureCamera.targetTexture;
                        RenderTexture prevActive = RenderTexture.active;
                        captureCamera.targetTexture = rt;
                        captureCamera.Render();
                        RenderTexture.active = rt;
                        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                        tex.Apply();
                        captureCamera.targetTexture = prevTarget;
                        RenderTexture.active = prevActive;

                        Color32[] cur = tex.GetPixels32();
                        if (f == 0)
                        {
                            firstPixels = cur;
                        }
                        else
                        {
                            long sum = 0;
                            int count = 0;
                            for (int p = 0; p < cur.Length; p += 16)
                            {
                                sum += Mathf.Abs(cur[p].r - firstPixels[p].r)
                                     + Mathf.Abs(cur[p].g - firstPixels[p].g)
                                     + Mathf.Abs(cur[p].b - firstPixels[p].b);
                                count++;
                            }
                            float diff = count > 0 ? sum / (float)count : 0f;
                            if (diff > maxMotion) maxMotion = diff;
                        }

                        File.WriteAllBytes(Path.Combine(dir, $"frame_{f:000}.png"), tex.EncodeToPNG());
                    }

                    rt.Release();
                    Destroy(rt);
                    Destroy(tex);

                    string line = $"{shot.shotName}: {frames}f motion={maxMotion:0.00}";
                    report.Add(line);
                    Debug.Log($"[EnemyShowcaseGifRecorder] {line}");
                }
            }

            Time.captureFramerate = prevCaptureFramerate;
            LastSummary = string.Join("\n", report);
            File.WriteAllText(Path.Combine(outputRootDir, "recording_done.txt"), LastSummary);
            IsRecording = false;
            IsFinished = true;
            Debug.Log("[EnemyShowcaseGifRecorder] RECORDING_ALL_COMPLETE");
        }
    }
}
