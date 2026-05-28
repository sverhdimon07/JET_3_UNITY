using UnityEngine;

public class SavingLoadingSystemBootstrap : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private PlayerController _playerController;
    [SerializeField] private CharacterControllerNew _characterController;

    private Interactor<PlayerSavingData> _playerInteractor;
    private Interactor<CharacterSavingData> _characterInteractor;

    private const string PLAYER_FILE = "player_save.json";
    private const string CHARACTER_FILE = "character_save.json";

    private void Awake()
    {
        var playerRepo = new JsonRepository<PlayerSavingData>(PLAYER_FILE);
        var characterRepo = new JsonRepository<CharacterSavingData>(CHARACTER_FILE);

        _playerInteractor = new Interactor<PlayerSavingData>(playerRepo);
        _characterInteractor = new Interactor<CharacterSavingData>(characterRepo);

        LoadAll();

        Application.quitting += OnApplicationQuitting;
    }

    private void OnDestroy()
    {
        Application.quitting -= OnApplicationQuitting;
    }

    private void OnApplicationQuitting()
    {
        SaveAll();
    }

    public void SaveAll()
    {
        SavePlayer();
        SaveCharacter();
    }

    public void LoadAll()
    {
        LoadPlayer();
        LoadCharacter();
    }

    private void SavePlayer()
    {
        if (_playerController == null)
        {
            Debug.LogError("PlayerController missing");
            return;
        }

        var data = new PlayerSavingData
        {
            position = _playerController.transform.position,
            rotation = _playerController.GameObjectPivot.rotation,
            //randomCounter = _playerController.GetRandomCounter()
        };

        _playerInteractor.Save(data);
        Debug.Log("Player saved");
    }

    private void LoadPlayer()
    {
        var data = _playerInteractor.Load();
        if (data != null)
        {
            _playerController.transform.position = data.position;
            _playerController.SetRenderAndSkeletonPivot(data.rotation);
            //_playerController.SetRandomCounter(data.randomCounter);
            Debug.Log("Player loaded");
        }
        else
        {
            Debug.Log("No player save file found");
        }
    }

    private void SaveCharacter()
    {
        if (_characterController == null)
        {
            Debug.Log("CharacterControllerNew missing");
            return;
        }

        var data = new CharacterSavingData
        {
            position = _characterController.transform.position,
            rotation = _characterController.transform.rotation
        };

        _characterInteractor.Save(data);
        Debug.Log("Character saved");
    }

    private void LoadCharacter()
    {
        var data = _characterInteractor.Load();
        if (data != null)
        {
            _characterController.transform.position = data.position;
            _characterController.transform.rotation = data.rotation;
            Debug.Log("Character loaded");
        }
        else
        {
            Debug.Log("No character save file found");
        }
    }
}
