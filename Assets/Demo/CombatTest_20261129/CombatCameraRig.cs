using UnityEngine;

namespace VampireCombatTest
{
    // Camera orbit and view rotation share one smoothed angle; never follow animated bones.
    public sealed class CombatCameraRig
    {
        public const float FreeYawSpeed=240, LockedYawSpeed=110;
        public bool Initialized { get; private set; }
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public float Reach { get; private set; }
        public Vector3 Focus { get; private set; }
        float yawVelocity,pitchVelocity,reachVelocity,collisionHold;
        Vector3 focusVelocity,lockOffset,lockVelocity;

        public void StopOrbit(){yawVelocity=0;}

        public void Tick(Camera camera,Transform subject,Transform target,float goalYaw,float goalPitch,float distance,float dt)
        {
            if(!camera || !subject || dt<=0)return;
            dt=Mathf.Min(dt,.05f);
            bool locked=target;
            Vector3 anchor=subject.position+Vector3.up*1.25f;
            if(!Initialized)
            {
                Yaw=goalYaw;Pitch=goalPitch;Focus=anchor;Reach=distance;Initialized=true;
            }
            Vector3 offset=Vector3.zero;
            if(locked)
            {
                Vector3 delta=target.position-subject.position;delta.y=0;
                // A close pass must not spin the camera 180 degrees around the player.
                if(delta.sqrMagnitude>.75f*.75f)
                {
                    float aim=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
                    float error=Mathf.DeltaAngle(Yaw,aim);
                    goalYaw=Mathf.Abs(error)>6 ? aim-Mathf.Sign(error)*4 : Yaw;
                }
                else goalYaw=Yaw;
                goalPitch=Mathf.Clamp(goalPitch,18,38);
                offset=Vector3.ClampMagnitude(delta*.10f,1);
            }
            Yaw=Mathf.SmoothDampAngle(Yaw,goalYaw,ref yawVelocity,locked ? .18f : .08f,
                locked?LockedYawSpeed:FreeYawSpeed,dt);
            Pitch=Mathf.SmoothDampAngle(Pitch,goalPitch,ref pitchVelocity,.12f,110,dt);
            lockOffset=Vector3.SmoothDamp(lockOffset,offset,ref lockVelocity,.20f,6,dt);
            Vector3 goalFocus=anchor+lockOffset;
            Vector3 focus=Focus;
            focus.x=Mathf.SmoothDamp(focus.x,goalFocus.x,ref focusVelocity.x,.12f,30,dt);
            focus.z=Mathf.SmoothDamp(focus.z,goalFocus.z,ref focusVelocity.z,.12f,30,dt);
            focus.y=Mathf.SmoothDamp(focus.y,goalFocus.y,ref focusVelocity.y,.22f,8,dt);
            Focus=focus;

            Quaternion rotation=Quaternion.Euler(Pitch,Yaw,0);
            Vector3 backward=rotation*Vector3.back;
            float safetyLimit=float.PositiveInfinity;
            if(Physics.SphereCast(Focus,.25f,backward,out var hit,Mathf.Max(distance,Reach),1<<8,QueryTriggerInteraction.Ignore))
                safetyLimit=Mathf.Max(.15f,hit.distance-.10f);
            float permitted=Mathf.Min(distance,safetyLimit);
            if(safetyLimit<Reach)
            {
                // Geometry retracts immediately; zoom input itself remains smooth.
                Reach=safetyLimit;reachVelocity=0;collisionHold=.12f;
            }
            else
            {
                collisionHold=Mathf.Max(0,collisionHold-dt);
                if(permitted<Reach || collisionHold<=0)
                    Reach=Mathf.Min(safetyLimit,Mathf.SmoothDamp(Reach,permitted,ref reachVelocity,permitted<Reach ? .16f : .35f,8,dt));
            }
            camera.transform.SetPositionAndRotation(Focus+backward*Reach,rotation);
        }
    }
}
