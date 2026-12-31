using System;
using UnityEngine;
using UnityEngine.Events;

namespace NeonDrive.Race
{
    [Serializable] public sealed class RaceIntEvent : UnityEvent<int> { }
    [Serializable] public sealed class RaceFloatEvent : UnityEvent<float> { }

    public sealed class RaceProgressManager : MonoBehaviour
    {
        [Min(1)] public int TotalLaps = 3;
        [Min(1)] public int CheckpointCount = 4;
        public Transform Player;
        public RaceIntEvent OnLapChanged = new RaceIntEvent();
        public RaceIntEvent OnCheckpointChanged = new RaceIntEvent();
        public RaceFloatEvent OnRaceTimeChanged = new RaceFloatEvent();
        public UnityEvent OnRaceFinished = new UnityEvent();

        public int CurrentLap { get; private set; } = 1;
        public int NextCheckpoint { get; private set; }
        public float RaceTime { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsFinished { get; private set; }

        public void StartRace()
        {
            CurrentLap = 1; NextCheckpoint = 0; RaceTime = 0f;
            IsFinished = false; IsRunning = true;
            OnLapChanged.Invoke(CurrentLap);
            OnCheckpointChanged.Invoke(NextCheckpoint);
        }

        public void RegisterCheckpoint(int index)
        {
            if (!IsRunning || IsFinished || index != NextCheckpoint) return;
            NextCheckpoint++;
            if (NextCheckpoint >= CheckpointCount)
            {
                NextCheckpoint = 0;
                CurrentLap++;
                if (CurrentLap > TotalLaps)
                {
                    CurrentLap = TotalLaps;
                    IsRunning = false; IsFinished = true;
                    OnRaceFinished.Invoke();
                    return;
                }
                OnLapChanged.Invoke(CurrentLap);
            }
            OnCheckpointChanged.Invoke(NextCheckpoint);
        }

        private void Update()
        {
            if (!IsRunning) return;
            RaceTime += Time.deltaTime;
            OnRaceTimeChanged.Invoke(RaceTime);
        }
    }

    [RequireComponent(typeof(Collider))]
    public sealed class RaceCheckpoint : MonoBehaviour
    {
        public RaceProgressManager Race;
        [Min(0)] public int CheckpointIndex;
        private void Reset() { GetComponent<Collider>().isTrigger = true; }
        private void OnTriggerEnter(Collider other)
        {
            if (Race == null || !other.transform.root.CompareTag("Player")) return;
            Race.RegisterCheckpoint(CheckpointIndex);
        }
    }
}