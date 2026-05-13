using Cinemachine;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    public GameObject playerPrefab;
    private GameObject player;
    public Vector3Int currentPlayerChunkPosition = Vector3Int.zero;
    public Vector3Int currentChunkCenter = Vector3Int.zero;

    public World world;

    public float detectionTime = 1;
    public CinemachineVirtualCamera virtualCamera;

    private void Awake()
    {
        Instance = this;
    }

    public void SpawnPlayer()
    {
        if (player != null)
            return;

        Vector3Int raycastStartPosition = new Vector3Int(world.chunkSize / 2, 100, world.chunkSize / 2);
        RaycastHit hit;
        if (Physics.Raycast(raycastStartPosition, Vector3.down, out hit, 120))
        {
            player = Instantiate(playerPrefab, hit.point + Vector3Int.up, Quaternion.identity);
            virtualCamera.Follow = player.transform.GetChild(0);
        }
    }

    private void Update()
    {
        if (player == null)
            return;

        Vector3Int newChunkPosition = WorldDataHelper.ChunkPositionFromBlockCoords(world, Vector3Int.RoundToInt(player.transform.position));

        if (newChunkPosition != currentPlayerChunkPosition)
        {
            Vector3Int delta = newChunkPosition - currentPlayerChunkPosition;
            
            Debug.Log("Load more chunks");
            currentPlayerChunkPosition = newChunkPosition;
            world.GenerateWorldAtPosition(currentPlayerChunkPosition, delta);
        }
    }
}
