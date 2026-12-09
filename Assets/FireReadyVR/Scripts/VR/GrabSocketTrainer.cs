using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using TMPro;

namespace FireReadyVR.Evacuation
{
    /// <summary>Guides the Grab/Socket practice station in VR and provides a PC preview.</summary>
    public sealed class GrabSocketTrainer : MonoBehaviour
    {
        public XRGrabInteractable item;
        public XRSocketInteractor socket;
        public Renderer statusLight;
        public TMP_Text statusText;

        Rigidbody body;
        Transform originalParent;
        Vector3 originalPosition;
        Quaternion originalRotation;
        bool desktopHeld;
        bool desktopDocked;

        static readonly Color Waiting = new Color(1f, .55f, .08f);
        static readonly Color Holding = new Color(.12f, .65f, .95f);
        static readonly Color Complete = new Color(.08f, .9f, .48f);

        public bool IsComplete => desktopDocked || (socket && socket.hasSelection);

        void Awake()
        {
            if (item)
            {
                body = item.GetComponent<Rigidbody>();
                originalParent = item.transform.parent;
                originalPosition = item.transform.position;
                originalRotation = item.transform.rotation;
            }
            Refresh("1  SAISIR LA RADIO\nVR : maintenez Grip / PC : E", Waiting);
        }

        void OnEnable()
        {
            if (item)
            {
                item.selectEntered.AddListener(OnItemSelected);
                item.selectExited.AddListener(OnItemReleased);
            }
            if (socket)
            {
                socket.selectEntered.AddListener(OnSocketSelected);
                socket.selectExited.AddListener(OnSocketReleased);
            }
        }

        void OnDisable()
        {
            if (item)
            {
                item.selectEntered.RemoveListener(OnItemSelected);
                item.selectExited.RemoveListener(OnItemReleased);
            }
            if (socket)
            {
                socket.selectEntered.RemoveListener(OnSocketSelected);
                socket.selectExited.RemoveListener(OnSocketReleased);
            }
        }

        void OnItemSelected(SelectEnterEventArgs args)
        {
            if (socket && ReferenceEquals(args.interactorObject, socket)) return;
            desktopHeld = false;
            Refresh("2  RADIO SAISIE\nApprochez-la du socle vert.", Holding);
        }

        void OnItemReleased(SelectExitEventArgs args)
        {
            if (socket && ReferenceEquals(args.interactorObject, socket)) return;
            if (!IsComplete) Refresh("Radio relâchée. Reprenez-la et visez le socle vert.", Waiting);
        }

        void OnSocketSelected(SelectEnterEventArgs args)
        {
            desktopHeld = false;
            desktopDocked = false;
            Refresh("EXERCICE RÉUSSI\nLa radio est fixée dans son socket.", Complete);
            PlayConfirmation();
        }

        void OnSocketReleased(SelectExitEventArgs args)
        {
            desktopDocked = false;
            if (!desktopHeld) Refresh("Radio retirée. Replacez-la dans le socle vert.", Waiting);
        }

        /// <summary>PC training fallback: E picks the radio, then E on the socket docks it.</summary>
        public bool TryDesktopInteract(Transform view)
        {
            if (!view || !item || !socket) return false;
            var ray = new Ray(view.position, view.forward);
            var hits = Physics.RaycastAll(ray, 3f, ~0, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (var hit in hits)
            {
                if (hit.collider.transform == view || hit.collider.transform.IsChildOf(view)) continue;
                bool hitsRadio = hit.collider.GetComponentInParent<XRGrabInteractable>() == item;
                bool hitsSocket = hit.collider.GetComponentInParent<XRSocketInteractor>() == socket;

                if (hitsSocket && desktopHeld)
                {
                    item.transform.SetParent(socket.attachTransform, false);
                    item.transform.localPosition = Vector3.zero;
                    item.transform.localRotation = Quaternion.identity;
                    if (body) { body.isKinematic = true; body.useGravity = false; }
                    desktopHeld = false;
                    desktopDocked = true;
                    Refresh("EXERCICE RÉUSSI\nLa radio est fixée dans son socket.", Complete);
                    PlayConfirmation();
                    return true;
                }

                if (hitsRadio)
                {
                    if (desktopHeld)
                    {
                        item.transform.SetParent(originalParent, true);
                        desktopHeld = false;
                        desktopDocked = false;
                        if (body) { body.isKinematic = true; body.useGravity = false; }
            Refresh("Radio relâchée. Reprenez-la et visez le socle vert.", Waiting);
                    }
                    else
                    {
                        item.transform.SetParent(view, false);
                        item.transform.localPosition = new Vector3(.22f, -.18f, .58f);
                        item.transform.localRotation = Quaternion.Euler(0, 90, 0);
                        if (body) { body.isKinematic = true; body.useGravity = false; }
                        desktopHeld = true;
                        Refresh("2  RADIO SAISIE\nVisez le socle vert et appuyez sur E.", Holding);
                    }
                    return true;
                }

                // A nearer solid object blocks the interaction just as it blocks the view.
                if (!hit.collider.isTrigger) return false;
            }
            return false;
        }

        public void ResetPractice()
        {
            if (!item) return;
            desktopHeld = false;
            desktopDocked = false;
            item.transform.SetParent(originalParent, true);
            item.transform.position = originalPosition;
            item.transform.rotation = originalRotation;
            if (body) { body.isKinematic = true; body.useGravity = false; }
            Refresh("1  SAISIR LA RADIO\nVR : maintenez Grip / PC : E", Waiting);
        }

        void Refresh(string text, Color color)
        {
            if (statusText) statusText.text = text;
            if (statusLight) statusLight.material.color = color;
        }

        void PlayConfirmation()
        {
            var clip = Resources.Load<AudioClip>("Confirm");
            if (clip && socket) AudioSource.PlayClipAtPoint(clip, socket.transform.position, .45f);
        }
    }
}
