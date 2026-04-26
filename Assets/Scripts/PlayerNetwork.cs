using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using System.Collections;
using System.Linq;

[RequireComponent(typeof(NetworkObject))]
public class PlayerNetwork : NetworkBehaviour
{
    public NetworkVariable<FixedString32Bytes> Nickname = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public NetworkVariable<int> HP = new(100, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public NetworkVariable<bool> IsAlive = new(true, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    [SerializeField] private GameObject _playerModel;

    private Transform[] _spawnPoints;
    private Coroutine _respawnCoroutine;

    private void Update()
    {
        if (IsOwner && Input.GetKeyDown(KeyCode.K))
        {
            DebugGUI.Log("[Input] K pressed -> Kill");
            if (IsServer) HP.Value = 0;
            else TestKillServerRpc();
        }
    }

    public override void OnNetworkSpawn()
    {
        DebugGUI.Log($"[Spawn] Owner: {OwnerClientId} | Server: {IsServer} | Client: {IsClient}");
        FindSpawnPoints();

        HP.OnValueChanged += OnHpChanged;
        IsAlive.OnValueChanged += OnIsAliveChanged;

        if (IsOwner)
            SubmitNicknameServerRpc(ConnectionUI.PlayerNickname);

        // При Owner Authority сервер НЕ может телепортировать напрямую.
        // Отправляем RPC клиенту, чтобы он установил позицию сам.
        if (IsServer && _spawnPoints != null && _spawnPoints.Length > 0)
        {
            ApplyPositionClientRpc(_spawnPoints[0].position);
            DebugGUI.Log($"[Server] Initial pos RPC sent: {_spawnPoints[0].position}");
        }
    }

    public override void OnNetworkDespawn()
    {
        HP.OnValueChanged -= OnHpChanged;
        IsAlive.OnValueChanged -= OnIsAliveChanged;

        if (_respawnCoroutine != null)
        {
            StopCoroutine(_respawnCoroutine);
            _respawnCoroutine = null;
        }
    }

    private void FindSpawnPoints()
    {
        GameObject[] spawns = GameObject.FindGameObjectsWithTag("SpawnPoint");
        _spawnPoints = spawns.Select(go => go.transform).ToArray();

        if (_spawnPoints.Length == 0)
        {
            DebugGUI.LogWarning("No 'SpawnPoint' tags found! Using fallback.");
            _spawnPoints = new Transform[] { transform };
        }
        else
        {
            DebugGUI.Log($"Found {_spawnPoints.Length} spawn points.");
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void SubmitNicknameServerRpc(string nickname)
    {
        string safe = string.IsNullOrWhiteSpace(nickname) ? $"Player_{OwnerClientId}" : nickname.Trim();
        Nickname.Value = safe;
    }

    private void OnHpChanged(int prev, int next)
    {
        DebugGUI.Log($"[NetVar] HP: {prev} -> {next} | IsServer: {IsServer} | IsAlive: {IsAlive.Value}");

        if (next <= 0 && IsAlive.Value)
        {
            if (IsServer)
            {
                DebugGUI.Log("[Server] Player died - starting respawn");
                Die();
            }
            else
            {
                DebugGUI.Log("[Client] Player died - waiting for server");
            }
        }
    }

    private void Die()
    {
        IsAlive.Value = false;
        if (_respawnCoroutine != null) StopCoroutine(_respawnCoroutine);
        _respawnCoroutine = StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        DebugGUI.Log("[Routine] Waiting 3s for respawn...");
        yield return new WaitForSeconds(3f);

        DebugGUI.Log("[Routine] Time's up - respawning directly");

        Vector3 spawnPos = Vector3.zero;
        if (_spawnPoints != null && _spawnPoints.Length > 0)
            spawnPos = _spawnPoints[Random.Range(0, _spawnPoints.Length)].position;

        ApplyPositionClientRpc(spawnPos);

        HP.Value = 100;
        IsAlive.Value = true;

        DebugGUI.Log($"[Server] Direct respawn at {spawnPos}");
        _respawnCoroutine = null;
    }

    [ClientRpc]
    private void ApplyPositionClientRpc(Vector3 pos)
    {
        if (!IsOwner) return;

        transform.position = pos;
        transform.rotation = Quaternion.identity;
        DebugGUI.Log($"[Client] APPLIED RESPAWN POSITION: {pos}");

        var movement = GetComponent<PlayerMovement>();

        var shooting = GetComponent<Shooting>();
        if (shooting != null) shooting.ResetAmmo();
    }

    private void OnIsAliveChanged(bool prev, bool next)
    {
        DebugGUI.Log($"[Client] IsAlive: {prev} -> {next}");
        if (_playerModel) _playerModel.SetActive(next);

        var cc = GetComponent<CharacterController>();
        if (cc) cc.enabled = next;

        var movement = GetComponent<PlayerMovement>();
        if (movement) movement.enabled = next;

        var shooting = GetComponent<Shooting>();
        if (shooting) shooting.enabled = next;
    }

    [ServerRpc]
    private void TestKillServerRpc() => HP.Value = 0;
}
