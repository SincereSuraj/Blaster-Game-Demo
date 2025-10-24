using UnityEngine;

using DG.Tweening;

namespace GIE
{
    public class GetItem_3D : MonoBehaviour
    {
        public Transform mTransform;
        public bool mIsInUse = false;
        System.Action mArriveAction;
        Transform mToWhere;

        public void PlayEffect(Vector3 from_where, Transform to_where, System.Action item_arrive_action)
        {
            mIsInUse = true;
            gameObject.SetActive(true);

            mTransform.position = from_where;
            mToWhere = to_where;
            mArriveAction = item_arrive_action;
            JumpAway();
        }

        void JumpAway()
        {
            float fly_duration = Vector3.Distance(mToWhere.position, mTransform.position) / GetItemEffect_3D.mInstance.mJumpFlySpeed;
            mTransform.DOMove(mToWhere.position, fly_duration).SetEase(Ease.OutQuad).OnComplete(() =>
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
