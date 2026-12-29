using System;
using System.Collections.Generic;
using UnityEngine;

// [B3] BOTTOM SCREEN — persistent HUD. HK's own Hud Canvas (masks / soul / geo) is re-layered onto hudLayer and
// mirrored by hudCam2 (FrameHudCams) into the shell's header band.
public partial class HKDualScreen
{
    // Camera ownership is local to the existing gameplay mirror, not a resident-fit certificate.
    // Preserve the complete owned projection/framing tuple before its first gameplay mutation.
    Camera hudCameraStateOwner, hudCameraStateSource;
    Transform hudCameraStateRoot;
    Rect hudCameraStateRect;
    float hudCameraStateAspect, hudCameraStateSize, hudCameraStateNear, hudCameraStateFar;
    bool hudCameraStateOrthographic;
    Vector3 hudCameraStatePosition;
    Quaternion hudCameraStateRotation;
    Matrix4x4 hudCameraStateProjection;

    void RestoreHudCameraState()
    {
        ResetNativeHudView();
        var owner = hudCameraStateOwner;
        if (owner != null)
        {
            // Restore the captured camera itself, NEVER a replacement hudCam2 identity.
            owner.rect = hudCameraStateRect; owner.aspect = hudCameraStateAspect;
            owner.orthographic = hudCameraStateOrthographic; owner.orthographicSize = hudCameraStateSize;
            owner.nearClipPlane = hudCameraStateNear; owner.farClipPlane = hudCameraStateFar;
            owner.transform.position = hudCameraStatePosition; owner.transform.rotation = hudCameraStateRotation;
            // Automatic projection regenerates from the restored inputs. Do not lock it by writing
            // an identical matrix; an actually different owned projection is restored explicitly.
            if (!owner.projectionMatrix.Equals(hudCameraStateProjection)) owner.projectionMatrix = hudCameraStateProjection;
        }
        hudCameraStateOwner = hudCameraStateSource = null; hudCameraStateRoot = null;
    }

    void ValidateHudCameraState(GameCameras cameras)
    {
        if (hudCameraStateOwner == null) return;
        if (hudCameraStateOwner != hudCam2 || cameras == null || hudCameraStateSource != cameras.hudCamera ||
            cameras.hudCanvas == null || hudCameraStateRoot != cameras.hudCanvas.transform)
            RestoreHudCameraState();
    }

    void CaptureHudCameraState(Camera source)
    {
        var cameras = resolvedGameCameras;
        ValidateHudCameraState(cameras);
        if (hudCam2 == null || source == null || cameras == null || cameras.hudCanvas == null) return;
        if (hudCameraStateOwner != null) return;
        hudCameraStateRect = hudCam2.rect; hudCameraStateAspect = hudCam2.aspect;
        hudCameraStateOrthographic = hudCam2.orthographic; hudCameraStateSize = hudCam2.orthographicSize;
        hudCameraStateNear = hudCam2.nearClipPlane; hudCameraStateFar = hudCam2.farClipPlane;
        hudCameraStatePosition = hudCam2.transform.position; hudCameraStateRotation = hudCam2.transform.rotation;
        hudCameraStateProjection = hudCam2.projectionMatrix;
        hudCameraStateSource = source; hudCameraStateRoot = cameras.hudCanvas.transform;
        hudCameraStateOwner = hudCam2;
    }

    // The existing HUD mirror is fitted at pre-cull, after this frame's generated
    // header reservations.
    void FrameHudCams(Camera src, bool blocked)
    {
        if (hudCam2 == null || src == null) { RestoreHudCameraState(); return; }
        bool nativeHidden = HudGlobalHide.IsHidden;
        if (nativeHidden) RestoreHudCameraState();
        else CaptureHudCameraState(src);
        if (nativeHidden) hudCam2.cullingMask = 0;
        else PrepareNativeHudView(blocked);

        effectsCam.orthographicSize = src.orthographicSize;
        effectsCam.transform.position = src.transform.position;
        effectsCam.transform.rotation = src.transform.rotation;
    }
}
