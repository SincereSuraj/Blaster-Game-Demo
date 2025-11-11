using UnityEngine;

using DG.Tweening;

namespace GIE
{
    public class GetItem_3D : MonoBehaviour
    {
        public Transform mTransform;
        public bool mIsInUse = false;
        System.Action mArriveAction;
        Vector3 mToWhere;

        public void PlayEffect(Vector3 from_where, Transform to_where, System.Action item_arrive_action)
        {
            mIsInUse = true;
            gameObject.SetActive(true);

            mTransform.position = from_where;
            mToWhere = UIToWorldPosition(to_where as RectTransform, Camera.main, 10);
            mArriveAction = item_arrive_action;
            JumpAway();
        }

        public Vector3 UIToWorldPosition(RectTransform uiElement, Camera cam, float distanceFromCamera = 5f)
        {
            Vector3 screenPos = RectTransformUtility.WorldToScreenPoint(null, uiElement.position);

            // Fix: project distance along camera's forward
            Vector3 camForward = cam.transform.forward;
            Vector3 camPos = cam.transform.position;
            Vector3 worldPointOnPlane = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 0f));

            return worldPointOnPlane + camForward.normalized * distanceFromCamera;
        }

        void JumpAway()
        {
            float fly_duration = Vector3.Distance(mToWhere, mTransform.position) / GetItemEffect_3D.mInstance.mJumpFlySpeed;
            mTransform.DOMove(mToWhere, fly_duration).SetEase(Ease.OutQuad).OnComplete(() =>
            {
                mArriveAction?.Invoke();
                mIsInUse = false;
                gameObject.SetActive(false);
            });
        }

        public Vector3 mAxe = Vector3.up;
        public float mSpeed = 10;

        void Update()
        {
            transform.RotateAround(transform.position, mAxe, mSpeed);
        }
    }
}
