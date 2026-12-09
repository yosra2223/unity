using UnityEngine;
using UnityEngine.EventSystems;

namespace FireReadyVR.Evacuation
{
    public sealed class MobileJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform handle;
        public float deadZone=.12f;
        public Vector2 Value {get;private set;}

        public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);
        public void OnDrag(PointerEventData eventData)
        {
            var rect=(RectTransform)transform;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,eventData.position,eventData.pressEventCamera,out var local)) return;
            float radius=Mathf.Min(rect.rect.width,rect.rect.height)*.5f;
            Vector2 normalized=Vector2.ClampMagnitude(local/Mathf.Max(1,radius),1);
            Value=normalized.magnitude<deadZone?Vector2.zero:normalized;
            if(handle) handle.anchoredPosition=normalized*radius*.62f;
        }

        public void OnPointerUp(PointerEventData eventData) => ResetStick();
        void OnDisable() => ResetStick();
        void ResetStick()
        {
            Value=Vector2.zero;
            if(handle) handle.anchoredPosition=Vector2.zero;
        }
    }
}
