using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using static PlayerBase;

public class PlayerManager : MonoBehaviour
{
    public static PlayerManager Instance { get; private set; }

    [SerializeField] private List<PlayerBase> _players = new List<PlayerBase>();
    [SerializeField] private CinemachineCamera _vcam;

    private int _currentPlayerIndex = 0;
    // UI에 인덱스 값 확인 CSK===========================//
    public int CurrentPlayerIndex => _currentPlayerIndex;
    //===================================================//
    [Header("HP Settings")]
    private float _hp;
    public float HP { get => _hp; set => _hp = value; }
    private float _maxHp = 100;
    public float MaxHP { get => _maxHp; set => _maxHp = value; }

    [Header("MoveSpeed Settings")]
    private float _moveSpeed = 5f;
    public float MoveSpeed { get => _moveSpeed; set => _moveSpeed = value; }

    [Header("AttackDamage Settings")]
    private float _attackDamage = 10f;
    public float AttackDamage { get => _attackDamage; set => _attackDamage = value; }

    [Header("Swap Settings")]
    [SerializeField] private float _swapCooldown = 1f; // 스왑 재사용 대기시간
    private bool _canSwap = true;
    public bool CanSwap { get => _canSwap; set => _canSwap = value; }

    public PlayerCondition _currentLocation = PlayerCondition.BASE;

    [Header("Skill Gauge")]
    public float _currentKnifeSkillGauge = 100f;
    public float _currentForkSkillGauge = 100f;

    [Header("Upgraded Dash Settings")]
    [SerializeField] public bool IsDashUpgradeUnlocked = true; // 보스 클리어 시 true로 변경
    public bool _isDashInvincible = false;    // 현재 대쉬 무적 상태인지 여부

    [Header("Upgrade Weapon Settings")]
    public WeaponType CurrentUpgradeType = WeaponType.DEFAULT;

    [Header("Purchased Items")]
    public List<string> PurchasedItemIDs { get; private set; } = new List<string>();

    [Header("Potion Buff Data")]
    public float potionHpBonus = 0;
    public float potionDamageBonus = 0;
    public float potionSpeedBonus = 0;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // 자식인 플레이어들도 함께 보호됨

            // 씬 로드 이벤트 등록
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        else
        {
            Destroy(gameObject);
        }

        for (int i = 0; i < _players.Count; i++)
        {
            _players[i].gameObject.SetActive(i == _currentPlayerIndex);
        }

        UpdateCameraTarget();
        _hp = _maxHp;
    }

    private void Start()
    {
        string currentSceneName = SceneManager.GetActiveScene().name;

        if (GameManager.Instance != null && currentSceneName == GameManager.Instance.baseSceneName)
        {
            LoadGame();
        }
        else
        {
            Debug.Log("다른씬에서 시작되어 로드를 건너뛰고 기본 데이터 사용");
        }

        if (StatusUIManager._Instance != null)
        {
            StatusUIManager._Instance.UpdateHealthUI(_hp, _maxHp);
        }

        Physics.IgnoreLayerCollision(LayerMask.NameToLayer("Invincible"), LayerMask.NameToLayer("Monster"), true);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }    

    private void OnEnable()
    {
        if (StatusUIManager._Instance != null)
        {
            StatusUIManager._Instance.UpdateHealthUI(_hp, _maxHp);
        }

    }

    private void Update()
    {
        
    }

    public PlayerBase GetCurrentPlayer()
    {
        if (_players == null || _players.Count == 0) return null;
        return _players[_currentPlayerIndex];
    }

    // 모든 플레이어의 입력 활성화/비활성화
    public void SetAllPlayersInput(bool enabled)
    {
        foreach (var player in _players)
        {
            if (enabled) player.EnableInput();
            else player.DisableInput();
        }
    }

    public void OnSwap()
    {
        if (!_canSwap) return;

        PlayerBase exitingPlayer = _players[_currentPlayerIndex];

        Vector3 lastPos = _players[_currentPlayerIndex].transform.position;
        Quaternion lastRot = _players[_currentPlayerIndex].transform.rotation;
        float lastVerticalVel = _players[_currentPlayerIndex].VerticalVelocity;
        int lastDirection = _players[_currentPlayerIndex].LastDirection;

        _currentPlayerIndex = (_currentPlayerIndex + 1) % _players.Count;
        PlayerBase enteringPlayer = _players[_currentPlayerIndex];

        Vector3 safeSpawnPos = lastPos;
        if (Physics.CheckSphere(safeSpawnPos, 0.4f, LayerMask.GetMask("Ground")))
        {
            safeSpawnPos -= new Vector3(lastDirection * 0.5f, 0, 0);
        }

        enteringPlayer.transform.position = safeSpawnPos + new Vector3(0, 0, 1.5f);
        enteringPlayer.transform.rotation = lastRot;

        enteringPlayer.VerticalVelocity = lastVerticalVel;
        enteringPlayer.LastDirection = lastDirection;
        enteringPlayer.CurrentComboStep = 0; // 콤보 초기화
        enteringPlayer.tag = "Player"; // 태그 활성화
        enteringPlayer.SwitchLayer(false); //플레이어로 레이어 변경
        if (_currentPlayerIndex == 0)
            enteringPlayer.OnMesh(_players[_currentPlayerIndex]._knifeMesh); // 메쉬 동기화
        else
            enteringPlayer.OnMesh(_players[_currentPlayerIndex]._forkMesh); // 메쉬 동기화

        enteringPlayer.gameObject.SetActive(true);
        enteringPlayer.ChangeInternalState(PlayerState.PARRY);
        enteringPlayer.EnableInput();

        enteringPlayer.ExecuteEnterDisplay();
        enteringPlayer.ActivateParryWindow();

        exitingPlayer.ExcuteExitDisplay();

        UpdateCameraTarget();

        StartCoroutine(SwapRestoreZRoutine(enteringPlayer, safeSpawnPos));

        StartCoroutine(SwapCooldownRoutine());
        StartCoroutine(SwapTimeRoutine());

        Physics.SyncTransforms();
    }

    private void UpdateCameraTarget()
    {
        if (_vcam != null)
        {
            _vcam.Follow = _players[_currentPlayerIndex].transform;
        }
    }

    public IEnumerator SwapTimeRoutine()
    {
        Time.timeScale = 0.1f; // Swap 시 일시적으로 느리게
        yield return new WaitForSecondsRealtime(0.5f); // 0.5초 동안 느리게 유지
        Time.timeScale = 1f; // 원래 속도로 복구
    }

    private IEnumerator SwapCooldownRoutine()
    {
        _canSwap = false;
        yield return new WaitForSeconds(_swapCooldown);
        _canSwap = true;
    }

    private IEnumerator SwapRestoreZRoutine(PlayerBase player, Vector3 targetPos)
    {
        player.IsZAxisLocked = false;

        float elapsed = 0f;
        float duration = 0.15f;
        Vector3 startPos = player.transform.position;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float percent = elapsed / duration;

            // Z축은 1.5에서 0으로, X/Y는 유지하며 복귀
            player.transform.position = Vector3.Lerp(startPos, targetPos, percent);
            yield return null;
        }

        player.transform.position = targetPos;

        player.IsZAxisLocked = true;
    }

    public void SetPlayerLocation(PlayerCondition location)
    {
        _currentLocation = location;
    }

    private void CheckPlayerLocation()
    {
        switch (_currentLocation)
        {
            case PlayerCondition.BASE:
                Heal(PlayerManager.Instance.MaxHP);
                break;
            case PlayerCondition.COMBAT:
                break;
            case PlayerCondition.ISDEAD:
                break;
        }
    }

    public void Heal(float amount)
    {
        HP += amount;
        if (HP > MaxHP)
        {
            HP = MaxHP;
        }

        if (StatusUIManager._Instance != null)
        {
            StatusUIManager._Instance.UpdateHealthUI(HP, MaxHP);
        }
    }


    public void PlayerDead()
    {
        PlayerBase currentPlayer = _players[_currentPlayerIndex];

        // 모든 플레이어 비활성화
        foreach (var player in _players)
        {
            player.SetPlayerVisible(false);
        }
        // 게임 오버 UI 표시
        Debug.Log("플레이어 사망 - 게임 오버");
        GameManager.Instance.OnPlayerDead();
    }

    //private void PlayerRevive(PlayerBase player)
    //{
    //    Heal(MaxHP); // HP 완전히 회복

    //    player.transform.position = _revivePoint.position;

    //    // 모든 플레이어 활성화
    //    player.SetPlayerVisible(true);

    //    _currentPlayerIndex = _players.IndexOf(player);
    //    UpdateCameraTarget();

    //    Physics.SyncTransforms();

    //    // 게임 오버 UI 숨김
    //    Debug.Log("플레이어 부활 - 게임 재개");
    //}


    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (GameManager.Instance == null) return;
        _vcam = FindFirstObjectByType<Unity.Cinemachine.CinemachineCamera>();

        _players[_currentPlayerIndex].SetPlayerVisible(true);

        GameObject spawnPoint = GameObject.Find("PlayerStart");
        if (spawnPoint != null)
        {
            MoveAllPlayers(spawnPoint.transform.position);
        }

        if (_vcam != null && _players != null && _players.Count > _currentPlayerIndex)
        {
            _vcam.Follow = _players[_currentPlayerIndex].transform;
            _vcam.LookAt = _players[_currentPlayerIndex].transform;

            _vcam.OnTargetObjectWarped(_players[_currentPlayerIndex].transform,
                _players[_currentPlayerIndex].transform.position - _vcam.transform.position);

        }
        else
        {
            Debug.LogWarning("새로운 씬에서 CinemachineCamera를 찾을 수 없습니다.");
        }

        if (StatusUIManager._Instance != null)
        {
            StatusUIManager._Instance.UpdateHealthUI(HP, MaxHP);
        }

    }

    public void LoadGame()
    {
        string path = Application.persistentDataPath + "/savefile.json";
        if (System.IO.File.Exists(path))
        {
            string json = System.IO.File.ReadAllText(path);
            SaveData data = JsonUtility.FromJson<SaveData>(json);

            // 플레이어 스탯 복구
            MaxHP = data.currentMaxHP;
            HP = data.currentMaxHP; // HP도 최대 HP로 초기화
            AttackDamage = data.currentAttackDamage;
            MoveSpeed = data.currentMoveSpeed;

            if (Economy.Instance != null)
            {
                Economy.Instance.SetGold(data.gold);
            }

            GameManager.Instance.maxClearedStageIndex = data.currentStageIndex;
            CurrentUpgradeType = data.currentUpgradeType;
            IsDashUpgradeUnlocked = data.isDashUpgradeUnlocked;

            Economy.Instance._savedHpIndex = data.savedHpIndex;
            Economy.Instance._savedDamageIndex = data.savedDamageIndex;
            Economy.Instance._savedMoveSpeedIndex = data.savedMoveSpeedIndex;

            var player = GetCurrentPlayer();
            if (player != null)
            {
                player.Controller.enabled = false; // 위치 이동 전 입력 비활성화
                player.transform.position = data.playerPosition;
                player.transform.rotation = data.playerRotation;
                player.Controller.enabled = true; // 위치 이동 후 입력 활성화
            }

            Debug.Log("게임 로드 완료! 위치: " + path);
        }
        else
        {
            Debug.LogWarning("저장된 게임이 없습니다. 위치: " + path);
        }
    }

    public void MoveAllPlayers(Vector3 pos)
    {
        if (_players == null || _players.Count == 0)
        {
            return;
        }

        foreach (var player in _players)
        {
            if (player == null) continue;

            if (player.Controller != null)
            {
                player.Controller.enabled = false;
                player.transform.position = pos;
                player.Controller.enabled = true;
            }
            else
            {
                player.transform.position = pos;
            }
        }

        Physics.SyncTransforms();
        //Debug.Log($"플레이어 위치 이동 완료: {pos}");
    }

    public void ResetPotionEffects()
    {
        // 현재 적용된 보너스만큼 스탯을 초기화
        if(potionHpBonus == 0 && potionDamageBonus == 0 && potionSpeedBonus == 0)
        {
            Debug.Log("초기화할 물약 효과가 없습니다.");
            return;
        }
        MaxHP -= potionHpBonus;
        AttackDamage -= potionDamageBonus;
        MoveSpeed -= potionSpeedBonus;

        // 현재 체력이 낮아진 최대 체력을 넘지 않게 조정
        HP = Mathf.Min(HP, MaxHP);

        // 기록된 보너스 수치를 리셋
        potionHpBonus = 0;
        potionDamageBonus = 0;
        potionSpeedBonus = 0;

        Debug.Log("모든 물약 효과가 초기화되었습니다.");
    }

    // 상점에서 아이템 구매 성공 시 호출되는 함수
    public void OnPurchaseSuccess(string itemID)
    {
        if (!PurchasedItemIDs.Contains(itemID))
        {
            PurchasedItemIDs.Add(itemID);

            // 상점에서 사자마자 굳이 세이브포인트로 안 가도 자동 저장이 되도록 처리
            // 씬에 세이브포인트 오브젝트가 있다면 그걸 참조해서 부르거나, 
            // 그냥 안전하게 세이브포인트의 SaveGame 로직을 직접 호출해도 됩니다.
            SavePoint savePoint = FindFirstObjectByType<SavePoint>();
            if (savePoint != null)
            {
                savePoint.SaveGame();
            }
        }
    }
}
