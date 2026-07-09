using System.Collections.Generic;
using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [System.Serializable]
    public class SoundClip
    {
        public string name;      // 키값 (예: "Dash", "Attack")
        public AudioClip clip;   // 실제 파일
    }

    [Header("Sound Resources")]
    public List<SoundClip> sfxList; // 인스펙터에서 등록할 리스트
    private Dictionary<string, AudioClip> _sfxDictionary = new Dictionary<string, AudioClip>();

    [Header("Pool Settings")]
    [SerializeField] private int _poolSize = 15;
    private List<AudioSource> _sfxPool = new List<AudioSource>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // 씬이 바뀌어도 파괴하지 않음
        }
        else
        {
            Destroy(gameObject); // 이미 존재한다면 새로 생긴 것은 즉시 파괴
            return;
        }

        // 1. 리스트에 있는 클립들을 딕셔너리에 등록
        foreach (var sound in sfxList)
        {
            if (!_sfxDictionary.ContainsKey(sound.name))
                _sfxDictionary.Add(sound.name, sound.clip);
        }

        // 2. AudioSource 풀 생성
        for (int i = 0; i < _poolSize; i++)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            _sfxPool.Add(source);
        }
    }

    public void PlaySFX(string clipName, float volume = 1f)
    {
        // 딕셔너리에 찾는 소리가 있는지 먼저 확인
        if (!_sfxDictionary.TryGetValue(clipName, out AudioClip targetClip))
        {
            Debug.LogWarning($"Sound {clipName} not found!");
            return;
        }

        // 풀에서 노는(재생 중이지 않은) AudioSource 찾기
        foreach (var source in _sfxPool)
        {
            if (!source.isPlaying)
            {
                source.clip = targetClip;
                source.volume = volume;
                source.Play();
                return;
            }
        }

        // 만약 모든 소스가 열일 중이라면? 0번 소스에 중첩 재생(OneShot)
        _sfxPool[0].PlayOneShot(targetClip, volume);
    }
}