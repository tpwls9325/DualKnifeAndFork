using UnityEngine;
using System;
using UnityEngine.SceneManagement;

public class Economy : MonoBehaviour
{
    public static Economy Instance { get; private set; }

    public static event Action<int> OnGoldChanged;

    [Header("Gold")]
    [SerializeField] private int _gold = 0; // 현재 골드

    [Header("Audio")]
    [SerializeField] private AudioSource _audioSource;   // 효과음을 재생할 오디오 소스
    [SerializeField] private AudioClip _getGoldSound;

    [Header("Upgrade Progress")]
    public int _savedHpIndex = 0;
    public int _savedDamageIndex = 0;
    public int _savedMoveSpeedIndex = 0;

    private void Awake()
    {
        if (Instance == null)
        {
            transform.SetParent(null);
            Instance = this;
            DontDestroyOnLoad(gameObject); 
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        if (_audioSource == null)
        {
            _audioSource = GetComponent<AudioSource>();
        }

        NotifyGoldChanged();
    }

    public int GetGold() => _gold;
    
    public void SetGold(int _amount)
    {
        _gold = _amount;
        if (_gold < 0) _gold = 0;
        // 골드 수정 후 이벤트를 발생시켜 구독 중인 UI들에 알림
        NotifyGoldChanged();
    }

    public void AddGold(int _amount)
    {
        if (_amount > 0)
        {
            if (_audioSource != null && _getGoldSound != null)
            {
                // PlayOneShot을 쓰면 사운드가 겹쳐서 들어와도(돈을 연속으로 획득해도) 안 끊기고 찰지게 다 재생됩니다.
                _audioSource.PlayOneShot(_getGoldSound);
            }
        }

        _gold += _amount;
        if (_gold < 0) _gold = 0;

        // 골드 수정 후 이벤트를 발생시켜 구독 중인 UI들에 알림
        NotifyGoldChanged();
    }

    public bool CanAfford(int _amount) => _gold >= _amount;

    public void SpendGold(int _amount)
    {
        if (CanAfford(_amount))
        {
            AddGold(-_amount);
            Debug.Log("남은 골드: " + _gold);
        }
    }

    private void NotifyGoldChanged()
    {
        OnGoldChanged?.Invoke(_gold);
    }
}