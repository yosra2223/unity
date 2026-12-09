using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace FireReadyVR.Evacuation
{
    /// <summary>Commande tactile légère pour tester le parcours sur téléphone.</summary>
    public sealed class MobileTouchControls : MonoBehaviour
    {
        public PlayerRig rig;
        public GameObject controlsGroup;
        public MobileJoystick moveStick;
        public MobileLookPad lookPad;
        public Button interactButton, crouchButton, pauseButton;
        public TMP_Text crouchLabel;

        bool crouched;
        bool interactQueued;

        void Awake()
        {
            if (interactButton) interactButton.onClick.AddListener(() => interactQueued = true);
            if (crouchButton) crouchButton.onClick.AddListener(ToggleCrouch);
            if (pauseButton) pauseButton.onClick.AddListener(() =>
            {
                var game = GameManager.Instance;
                if (game && game.CanMove) game.Pause();
            });
        }

        void Update()
        {
            var game = GameManager.Instance;
            bool visible = Application.isMobilePlatform && rig && !rig.IsVR && game && game.CanMove;
            if (controlsGroup && controlsGroup.activeSelf != visible)
                controlsGroup.SetActive(visible);
        }

        public Vector2 Move => moveStick ? moveStick.Value : Vector2.zero;
        public Vector2 ConsumeLook()
        {
            return lookPad ? lookPad.ConsumeDelta() : Vector2.zero;
        }

        public bool ConsumeInteract()
        {
            bool queued = interactQueued;
            interactQueued = false;
            return queued;
        }

        public bool IsCrouched => crouched;

        void ToggleCrouch()
        {
            crouched = !crouched;
            if (crouchLabel) crouchLabel.text = crouched ? "SE RELEVER" : "S’ACCROUPIR";
        }
    }

}
