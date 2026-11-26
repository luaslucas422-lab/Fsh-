// Fsh Cam - smooth spectator camera with 4 modes. Renders to a texture shown on the Fsh panel.
// Drop this component into any Unity VR project (or a BepInEx mod) to get the same camera there.
using UnityEngine;

namespace Fsh
{
    public class FshCam : MonoBehaviour
    {
        public Transform head;              // usually OVRCameraRig/CenterEyeAnchor
        public Camera cam;
        public RenderTexture output;

        Vector3 _tripodPos; Quaternion _tripodRot;
        float _orbitAngle;

        public static FshCam Create(Transform head)
        {
            var go = new GameObject("FshCam");
            var c = go.AddComponent<FshCam>();
            c.head = head;
            c.cam = go.AddComponent<Camera>();
            c.output = new RenderTexture(1280, 720, 24);
            c.cam.targetTexture = c.output;
            c.cam.stereoTargetEye = StereoTargetEyeMask.None;
            c.cam.depth = -10;
            go.transform.SetPositionAndRotation(head.position, head.rotation);
            c.PlaceTripod();
            return c;
        }

        public void PlaceTripod()
        {
            _tripodPos = head.position + head.forward * 1.5f + Vector3.up * 0.2f;
            _tripodRot = Quaternion.LookRotation(head.position - _tripodPos);
        }

        void LateUpdate()
        {
            if (!head) return;
            var p = FshSettings.Current;
            cam.fieldOfView = Mathf.Clamp(p.camFov, 40f, 130f);

            // smoothness 0 = locked to head, 0.98 = very floaty. Frame-rate independent.
            float t = 1f - Mathf.Pow(Mathf.Clamp(p.smoothness, 0f, 0.98f), Time.deltaTime * 60f);

            Vector3 targetPos; Quaternion targetRot;
            Quaternion yaw = Quaternion.Euler(0, head.eulerAngles.y, 0);
            switch (p.camMode)
            {
                case CamMode.ThirdPersonFollow:
                    targetPos = head.position + yaw * new Vector3(0.3f, 0.35f, -1.6f);
                    targetRot = Quaternion.LookRotation(head.position + yaw * Vector3.forward * 2f - targetPos);
                    break;
                case CamMode.FixedTripod:
                    targetPos = _tripodPos;
                    targetRot = Quaternion.LookRotation(head.position - _tripodPos);
                    break;
                case CamMode.Orbit:
                    _orbitAngle += Time.deltaTime * 12f;
                    targetPos = head.position + Quaternion.Euler(0, _orbitAngle, 0) * new Vector3(0, 0.3f, -2f);
                    targetRot = Quaternion.LookRotation(head.position - targetPos);
                    break;
                default: // FirstPersonSmooth: keep position tight, smooth rotation, kill roll (head tilt)
                    targetPos = head.position;
                    var e = head.eulerAngles;
                    targetRot = Quaternion.Euler(e.x, e.y, 0);
                    transform.position = Vector3.Lerp(transform.position, targetPos, Mathf.Max(t, 0.5f));
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, t);
                    return;
            }
            transform.position = Vector3.Lerp(transform.position, targetPos, t);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, t);
        }
    }
}
