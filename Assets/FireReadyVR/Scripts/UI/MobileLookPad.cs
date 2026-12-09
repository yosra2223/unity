using UnityEngine;
using UnityEngine.EventSystems;

namespace FireReadyVR.Evacuation
{
    public sealed class MobileLookPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        int pointerId=int.MinValue;
        Vector2 delta;

        public void OnPointerDown(PointerEventData eventData) => pointerId=eventData.pointerId;
        public void OnDrag(PointerEventData eventData)
        {
            if(eventData.pointerId==pointerId) delta+=eventData.delta;
        }
        public void OnPointerUp(PointerEventData eventData)
        {
            if(eventData.pointerId==pointerId) pointerId=int.MinValue;
        }
        public Vector2 ConsumeDelta()
        {
            Vector2 result=delta;
            delta=Vector2.zero;
            return result;
        }
        void OnDisable()
        {
            pointerId=int.MinValue;
            delta=Vector2.zero;
        }
    }
}
