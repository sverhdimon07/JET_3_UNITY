/*
using Unity.Netcode;
using UnityEngine;

public class Projectile : NetworkBehaviour
{
    [SerializeField] private float _speed = 18f;
    [SerializeField] private int _damage = 20;

    private void Update()
    {
        transform.Translate(Vector3.forward * _speed * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer) return;

        var target = other.GetComponent<PlayerNetwork>();
        if (target == null) return;

        if (target.OwnerClientId == OwnerClientId) return;

        int newHp = Mathf.Max(0, target.HP.Value - _damage);
        target.HP.Value = newHp;

        NetworkObject.Despawn(true);
    }
}
*/

/*
using FishNet.Object;
using UnityEngine;

public class Projectile : NetworkBehaviour
{
    [SerializeField] private float _speed = 18f;
    [SerializeField] private int _damage = 20;

    private void Update()
    {
        transform.Translate(Vector3.forward * _speed * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!base.IsServerInitialized) return;

        var target = other.GetComponent<PlayerNetwork>();
        if (target == null) return;

        // Проверка на дружественный огонь
        if (target.OwnerId == base.OwnerId) return;

        int newHp = Mathf.Max(0, target.HP - _damage);
        target.HP = newHp;

        // FishNet: деспаун через ServerManager
        ServerManager.Despawn(gameObject);
    }
}
*/

/*
using FishNet.Object;
using UnityEngine;

public class Projectile : NetworkBehaviour
{
    [SerializeField] private float _speed = 18f;
    [SerializeField] private int _damage = 20;

    private void Update()
    {
        transform.Translate(Vector3.forward * _speed * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        // Только сервер обрабатывает столкновения
        if (!IsServerInitialized) return;

        var target = other.GetComponent<PlayerNetwork>();
        if (target == null) return;

        if (target.Owner.ClientId == Owner.ClientId) return;

        int newHp = Mathf.Max(0, target.HP.Value - _damage);
        target.HP.Value = newHp;

        // Деспавним снаряд
        base.Despawn();
    }
}
*/




/*
using FishNet.Object;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Projectile : NetworkBehaviour
{
    [SerializeField] private float _speed = 18f;
    [SerializeField] private int _damage = 20;

    private int _creatorObjectId = -1;
    private Rigidbody _rb;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        if (_rb != null)
        {
            _rb.useGravity = false;
            _rb.isKinematic = false;
            _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        }
    }

    public void Initialize(int creatorId)
    {
        _creatorObjectId = creatorId;

        if (_rb != null)
        {
            _rb.linearVelocity = transform.forward * _speed;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Физику урона обрабатывает только сервер
        if (!IsServerInitialized) return;

        // Ищем компонент на самом объекте или в его родительских объектах
        var target = other.GetComponentInParent<PlayerNetwork>();
        if (target == null) return;

        // Если пуля не успела инициализироваться (-1) или попала в создателя — игнорируем
        if (_creatorObjectId == -1 || target.ObjectId == _creatorObjectId)
        {
            return;
        }

        // Наносим урон через централизованный метод
        target.TakeDamage(_damage);

        // Удаляем пулю из сети
        base.Despawn();
    }
}
*/


using FishNet.Object;
using UnityEngine;

public class Projectile : NetworkBehaviour
{
    [SerializeField] private float _speed = 18f;
    [SerializeField] private int _damage = 20;
    [SerializeField] private float _ignoreOwnerTime = 0.1f;

    private float _spawnTime;
    private bool _initialized;

    public override void OnStartNetwork()
    {
        base.OnStartNetwork();
        _spawnTime = Time.time;
        _initialized = true;
    }

    private void Update()
    {
        if (!_initialized) return;
        transform.Translate(Vector3.forward * _speed * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log($"[Projectile] Trigger with {other.name}");

        if (!base.IsServerStarted) return;
        if (!_initialized) return;

        if (Time.time < _spawnTime + _ignoreOwnerTime)
        {
            NetworkObject ownerNetObj = other.GetComponentInParent<NetworkObject>();
            if (ownerNetObj != null && ownerNetObj.OwnerId == OwnerId)
                return;
        }

        PlayerNetwork target = other.GetComponentInParent<PlayerNetwork>();
        if (target == null)
        {
            Debug.Log("[Projectile] No PlayerNetwork on target");
            return;
        }

        Debug.Log($"[Projectile] HIT target OwnerId={target.OwnerId}, myOwner={OwnerId}");

        if (target.OwnerId == OwnerId) return;

        int newHp = Mathf.Max(0, target.HP.Value - _damage);
        target.HP.Value = newHp;
        Debug.Log($"[Projectile] DAMAGE: {_damage}, new HP={target.HP.Value}");

        base.Despawn();
    }
}