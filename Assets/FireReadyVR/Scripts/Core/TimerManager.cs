using UnityEngine;
namespace FireReadyVR.Evacuation
{
    public class TimerManager : MonoBehaviour
    {
        public float Elapsed { get; private set; }
        public bool Running { get; private set; }
        public void ResetTimer() { Elapsed=0; Running=false; }
        public void Begin() { ResetTimer(); Running=true; }
        public void Stop() { Running=false; }
        void Update() { if(Running && GameManager.Instance.State==ScenarioState.Running) Elapsed+=Time.unscaledDeltaTime; }
        public static string Format(float time) => System.TimeSpan.FromSeconds(time).ToString(@"mm\:ss");
    }
}
