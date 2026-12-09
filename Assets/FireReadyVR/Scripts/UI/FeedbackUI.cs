using UnityEngine;
using TMPro;
namespace FireReadyVR.Evacuation
{
    public class FeedbackUI : MonoBehaviour
    {
        public TMP_Text label;
        public AudioSource audioSource;
        public AudioClip confirmation, warning;
        float lastSoundTime=-10;
        string lastMessage;
        public void Show(string text,bool error)
        {
            label.text=text;
            label.color=error?new Color(1,.65f,.3f):Color.white;
            // Une collision suivie sur plusieurs images ne doit pas superposer des dizaines de sons.
            if(audioSource && audioSource.isActiveAndEnabled && (text!=lastMessage || Time.unscaledTime-lastSoundTime>.8f))
            { audioSource.PlayOneShot(error?warning:confirmation,.15f); lastSoundTime=Time.unscaledTime; }
            lastMessage=text;
        }
    }
}
