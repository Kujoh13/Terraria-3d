using Cinemachine;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    public GameObject playerPrefab;
    private GameObject player;
    public Vector3Int currentPlayerChunkPosition = Vector3Int.zero;
    public Vector3Int currentChunkCenter = Vector3Int.zero;
    private bool wasNearTop;
    private bool wasNearBottom;

    public World world;

    public float detectionTime = 1;
    public CinemachineVirtualCamera virtualCamera;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        //Application.targetFrameRate = 60;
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

        Vector3Int playerBlockPosition = Vector3Int.FloorToInt(player.transform.position);

        Vector3Int newChunkPosition = WorldDataHelper.ChunkPositionFromBlockCoords(world, playerBlockPosition);

        int localY = playerBlockPosition.y - newChunkPosition.y;

        bool nearTop = localY >= world.chunkHeight - world.verticalChunkEdgeRenderThreshold;

        bool nearBottom =  localY < world.verticalChunkEdgeRenderThreshold;

        bool chunkChanged = newChunkPosition != currentPlayerChunkPosition;

        bool verticalEdgeStateChanged = nearTop != wasNearTop || nearBottom != wasNearBottom;

        if (chunkChanged || verticalEdgeStateChanged)
        {
            Debug.Log("Load more chunks");

            currentPlayerChunkPosition = newChunkPosition;
            wasNearTop = nearTop;
            wasNearBottom = nearBottom;

            world.GenerateWorldAtPosition(currentPlayerChunkPosition, playerBlockPosition.y);
        }
    }
}
