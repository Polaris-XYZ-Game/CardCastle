using UnityEngine;
using Cinemachine;

public class PlayerManager : MonoBehaviour
{
    public static PlayerManager Instance;
    public PlayerController player { get; private set; }
    public Rigidbody2D rb { get; private set; }
    private CinemachineVirtualCameraBase[] followCameras;

    private void Awake()
    {
        if (Instance == null) Instance = this;

        player = GetComponent<PlayerController>();
        rb = GetComponentInChildren<Rigidbody2D>();
        CacheFollowCameras();
    }

    public void ResetPlayerToBattleCenter()
    {
        Transform playerTransform = player != null ? player.transform : transform;
        Vector3 previousPosition = playerTransform.position;
        Vector3 targetPosition = playerTransform.position;

        if (MapBounds.TryGetActiveBounds(out Rect boundsRect))
        {
            targetPosition.x = boundsRect.center.x;
            targetPosition.y = boundsRect.center.y;
        }
        else
        {
            targetPosition.x = 0f;
            targetPosition.y = 0f;
        }

        targetPosition = MapBounds.ClampToMap(targetPosition);
        Vector3 warpDelta = targetPosition - previousPosition;
        bool didWarp = warpDelta.sqrMagnitude > 0.0001f;
        playerTransform.position = targetPosition;

        Rigidbody2D body = rb != null ? rb : playerTransform.GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.velocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.position = targetPosition;
        }

        if (didWarp)
        {
            SyncCamerasToPlayerWarp(playerTransform, warpDelta);
        }
    }

    private void CacheFollowCameras()
    {
        followCameras = FindObjectsOfType<CinemachineVirtualCameraBase>();
    }

    private void SyncCamerasToPlayerWarp(Transform playerTransform, Vector3 warpDelta)
    {
        if (followCameras == null || followCameras.Length == 0)
        {
            CacheFollowCameras();
        }

        bool syncedVirtualCamera = false;
        for (int i = 0; i < followCameras.Length; i++)
        {
            CinemachineVirtualCameraBase virtualCamera = followCameras[i];
            if (virtualCamera == null) continue;

            if (virtualCamera.Follow == playerTransform)
            {
                virtualCamera.OnTargetObjectWarped(playerTransform, warpDelta);
                virtualCamera.PreviousStateIsValid = false;
                syncedVirtualCamera = true;
            }
        }

        Camera mainCamera = Camera.main;
        if (mainCamera == null || syncedVirtualCamera) return;

        Transform cameraTransform = mainCamera.transform;
        Vector3 cameraPosition = cameraTransform.position;
        cameraPosition.x = playerTransform.position.x;
        cameraPosition.y = playerTransform.position.y;
        cameraTransform.position = cameraPosition;
    }
}
