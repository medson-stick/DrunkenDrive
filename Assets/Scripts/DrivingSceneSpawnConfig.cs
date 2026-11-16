using UnityEngine;

public class DrivingSceneSpawnConfig : MonoBehaviour
{
    [SerializeField]
    [Tooltip("Where the car and player spawn when arriving from the Home scene.")]
    private Transform homeSpawnPoint;

    [SerializeField]
    [Tooltip("Where the car and player spawn when arriving from the Party scene.")]
    private Transform partySpawnPoint;

    [SerializeField]
    [Tooltip("Optional. If set, the car and camera face this object when spawning from Home. Otherwise the Home Spawn Point's rotation is used.")]
    private Transform homeFacingTarget;

    [SerializeField]
    [Tooltip("Optional. If set, the car and camera face this object when spawning from Party. Otherwise the Party Spawn Point's rotation is used.")]
    private Transform partyFacingTarget;

    public Transform HomeSpawnPoint => homeSpawnPoint;
    public Transform PartySpawnPoint => partySpawnPoint;
    public Transform HomeFacingTarget => homeFacingTarget;
    public Transform PartyFacingTarget => partyFacingTarget;
}
