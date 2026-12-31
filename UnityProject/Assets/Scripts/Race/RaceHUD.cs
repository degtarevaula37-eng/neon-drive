using UnityEngine;
using UnityEngine.UI;

namespace NeonDrive.Race
{
    public sealed class RaceHUD : MonoBehaviour
    {
        public RaceProgressManager Race;
        public Text LapText;
        public Text TimerText;
        public Text StatusText;

        private void OnEnable()
        {
            if (Race == null) return;
            Race.OnLapChanged.AddListener(UpdateLap);
            Race.OnRaceFinished.AddListener(ShowFinished);
        }
        private void OnDisable()
        {
            if (Race == null) return;
            Race.OnLapChanged.RemoveListener(UpdateLap);
            Race.OnRaceFinished.RemoveListener(ShowFinished);
        }
        private void Update()
        {
            if (Race == null) return;
            if (TimerText != null) TimerText.text = FormatTime(Race.RaceTime);
            if (StatusText != null && Race.IsRunning) StatusText.text = "CHECKPOINT " + (Race.NextCheckpoint + 1);
        }
        private void UpdateLap(int lap)
        {
            if (LapText != null) LapText.text = "LAP " + lap + " / " + Race.TotalLaps;
        }
        private void ShowFinished()
        {
            if (StatusText != null) StatusText.text = "FINISH  " + FormatTime(Race.RaceTime);
        }
        private static string FormatTime(float value)
        {
            int minutes = Mathf.FloorToInt(value / 60f);
            float seconds = value - minutes * 60f;
            return minutes.ToString("00") + ":" + seconds.ToString("00.000");
        }
    }
}