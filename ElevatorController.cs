using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public enum DoorSlideMode
{
    MeetInMiddle = 0,
    OneDirection = 1
}

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class ElevatorController : UdonSharpBehaviour
{
    [Header("Doors & Animation")]
    public Transform leftDoor;
    public Transform rightDoor;
    public DoorSlideMode doorSlideMode = DoorSlideMode.MeetInMiddle;
    public Vector3 leftClosedLocalPos = Vector3.zero;
    public Vector3 rightClosedLocalPos = Vector3.zero;
    public Vector3 openOffsetPerDoor = new Vector3(-1.2f, 0f, 0f);
    public float doorSpeed = 2.5f;
    public float autoCloseDelay = 3.5f;

    [Header("Call & Proximity Behavior")]
    [Tooltip("Default true: skip calling and auto-open doors when players are near the outside zone.")]
    public bool skipCallAndAutoOpenInZone = true;
    [Tooltip("Optional collider reference (for Inspector clarity); assign this script to the outside trigger or forward trigger events.")]
    public Collider outsideProximityZone;

    [Header("Buttons & VR Options")]
    public bool buttonVrOnly = false;
    public AudioSource buttonAudioSource;
    public AudioClip buttonClickClip;

    [Header("Interior Music & Arrival")]
    public AudioSource insideMusicSource;
    public AudioSource arrivalAudioSource;
    public AudioClip arrivalChimeClip;

    [Header("Optional Teleport / Second Cab")]
    public bool teleportOnArrive = false;
    public Transform sourceCabReference;
    public Transform targetCabReference;
    public Transform targetFloorSpawn;
    public Transform movingCabRoot;
    public Vector3 movingCabTargetLocalPos;
    public bool moveCabInsteadOfTeleport = false;

    [UdonSynced, FieldChangeCallback(nameof(SyncedDoorsOpen))]
    private bool _syncedDoorsOpen = false;

    private bool _localDoorsOpen = false;
    private float _autoCloseTimer = -1f;
    private int _playersInOutsideZone = 0;
    private bool _localInsideElevator = false;

    public bool SyncedDoorsOpen
    {
        get => _syncedDoorsOpen;
        set
        {
            _syncedDoorsOpen = value;
            _localDoorsOpen = value;
            _autoCloseTimer = _localDoorsOpen ? autoCloseDelay : -1f;
        }
    }

    private void Start()
    {
        if (leftDoor != null) leftDoor.localPosition = leftClosedLocalPos;
        if (rightDoor != null) rightDoor.localPosition = rightClosedLocalPos;

        if (insideMusicSource != null)
        {
            insideMusicSource.loop = true;
            if (insideMusicSource.isPlaying) insideMusicSource.Stop();
        }
    }

    private void Update()
    {
        AnimateDoors();

        if (Networking.IsOwner(gameObject) && _syncedDoorsOpen && _playersInOutsideZone <= 0 && _autoCloseTimer > 0f)
        {
            _autoCloseTimer -= Time.deltaTime;
            if (_autoCloseTimer <= 0f)
            {
                SetDoorsOpenNetworked(false);
            }
        }

        if (moveCabInsteadOfTeleport && movingCabRoot != null)
        {
            movingCabRoot.localPosition = Vector3.Lerp(
                movingCabRoot.localPosition,
                movingCabTargetLocalPos,
                Time.deltaTime * doorSpeed
            );
        }
    }

    private void AnimateDoors()
    {
        Vector3 leftTarget;
        Vector3 rightTarget;

        if (!_localDoorsOpen)
        {
            leftTarget = leftClosedLocalPos;
            rightTarget = rightClosedLocalPos;
        }
        else if (doorSlideMode == DoorSlideMode.MeetInMiddle)
        {
            // Closed = met in middle; open = slide outward in opposite X directions
            Vector3 mag = new Vector3(Mathf.Abs(openOffsetPerDoor.x), openOffsetPerDoor.y, openOffsetPerDoor.z);
            leftTarget = leftClosedLocalPos - mag;
            rightTarget = rightClosedLocalPos + mag;
        }
        else
        {
            // Both doors slide in the same direction to open, returning in the opposite direction to close
            leftTarget = leftClosedLocalPos + openOffsetPerDoor;
            rightTarget = rightClosedLocalPos + openOffsetPerDoor;
        }

        if (leftDoor != null)
        {
            leftDoor.localPosition = Vector3.Lerp(leftDoor.localPosition, leftTarget, Time.deltaTime * doorSpeed);
        }

        if (rightDoor != null)
        {
            rightDoor.localPosition = Vector3.Lerp(rightDoor.localPosition, rightTarget, Time.deltaTime * doorSpeed);
        }
    }

    public override void OnPlayerTriggerEnter(VRCPlayerApi player)
    {
        if (player == null || !player.IsValid()) return;

        // If this script is on the outside proximity trigger
        if (outsideProximityZone == null || gameObject.GetComponent<Collider>() == outsideProximityZone)
        {
            _playersInOutsideZone++;
            if (skipCallAndAutoOpenInZone)
            {
                SetDoorsOpenNetworked(true);
            }
        }

        if (player.isLocal)
        {
            SetLocalInsideElevator(true);
        }
    }

    public override void OnPlayerTriggerExit(VRCPlayerApi player)
    {
        if (player == null) return;

        if (outsideProximityZone == null || gameObject.GetComponent<Collider>() == outsideProximityZone)
        {
            _playersInOutsideZone = Mathf.Max(0, _playersInOutsideZone - 1);
            if (_playersInOutsideZone == 0 && skipCallAndAutoOpenInZone)
            {
                _autoCloseTimer = autoCloseDelay;
            }
        }

        if (player.isLocal && !player.IsValid())
        {
            SetLocalInsideElevator(false);
        }
    }

    // Call from UI Button / Interactable when skipCallAndAutoOpenInZone is false or to toggle doors
    public void OnCallOrDoorButtonPressed()
    {
        if (!CanLocalPlayerUseButton()) return;

        PlayButtonSound();

        if (!skipCallAndAutoOpenInZone)
        {
            SetDoorsOpenNetworked(true);
        }
        else
        {
            SetDoorsOpenNetworked(!_localDoorsOpen);
        }
    }

    // Call from floor button / arrival trigger to send/arrive at floor
    public void OnArriveAtFloor()
    {
        if (!CanLocalPlayerUseButton()) return;

        PlayButtonSound();

        VRCPlayerApi localPlayer = Networking.LocalPlayer;
        if (localPlayer != null && localPlayer.IsValid() && teleportOnArrive)
        {
            if (sourceCabReference != null && targetCabReference != null)
            {
                Vector3 localOffset = sourceCabReference.InverseTransformPoint(localPlayer.GetPosition());
                Vector3 destPos = targetCabReference.TransformPoint(localOffset);
                Quaternion relRot = Quaternion.Inverse(sourceCabReference.rotation) * localPlayer.GetRotation();
                localPlayer.TeleportTo(destPos, targetCabReference.rotation * relRot);
            }
            else if (targetFloorSpawn != null)
            {
                localPlayer.TeleportTo(targetFloorSpawn.position, targetFloorSpawn.rotation);
            }
        }

        PlayArrivalSound();
        SetDoorsOpenNetworked(true);
    }

    public void SetLocalInsideElevator(bool inside)
    {
        _localInsideElevator = inside;
        if (insideMusicSource == null) return;

        if (_localInsideElevator)
        {
            if (!insideMusicSource.isPlaying) insideMusicSource.Play();
        }
        else
        {
            if (insideMusicSource.isPlaying) insideMusicSource.Stop();
        }
    }

    private bool CanLocalPlayerUseButton()
    {
        VRCPlayerApi localPlayer = Networking.LocalPlayer;
        if (localPlayer == null || !localPlayer.IsValid()) return false;
        if (buttonVrOnly && !localPlayer.IsUserInVR()) return false;
        return true;
    }

    private void SetDoorsOpenNetworked(bool open)
    {
        _localDoorsOpen = open;
        _autoCloseTimer = open ? autoCloseDelay : -1f;

        if (!Networking.IsOwner(gameObject))
        {
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        }

        _syncedDoorsOpen = open;
        RequestSerialization();
    }

    private void PlayButtonSound()
    {
        if (buttonAudioSource != null && buttonClickClip != null)
        {
            buttonAudioSource.PlayOneShot(buttonClickClip);
        }
    }

    private void PlayArrivalSound()
    {
        if (arrivalAudioSource != null && arrivalChimeClip != null)
        {
            arrivalAudioSource.PlayOneShot(arrivalChimeClip);
        }
    }
}