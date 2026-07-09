using System.Collections;
using UnityEngine;

public class SavePoint : MonoBehaviour
{
    private bool _isPlayerInPosition = false;
    private bool _isSaving = false; // 저장 중인지 여부

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) _isPlayerInPosition = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player")) _isPlayerInPosition = false;
    }

    private void Update()
    {
        // 1. 플레이어가 영역 안에 있고
        // 2. PlayerBase의 MoveInput.y가 0보다 큰지(윗방향키) 확인
        if (_isPlayerInPosition && !_isSaving)
        {
            var currentPlayer = PlayerManager.Instance.GetCurrentPlayer(); // 현재 활성화된 플레이어 가져오기
            if (currentPlayer != null && currentPlayer.MoveInput.y > 0.5f)
            {
                StartCoroutine(SaveGameWithCooldownRoutine());
            }
        }
    }

    private IEnumerator SaveGameWithCooldownRoutine()
    {
        if (_isPlayerInPosition && !_isSaving)
        {
            _isSaving = true; // 저장 시작
            SaveGame();
            yield return new WaitForSeconds(3f);
            _isSaving = false; // 저장 완료, 다시 저장 가능
        }
    }

    public void SaveGame()
    {
        SaveData data = new SaveData();
        data.currentStageIndex = GameManager.Instance.maxClearedStageIndex; // 매니저에 저장된 값 활용
        data.gold = Economy.Instance.GetGold();
        data.currentUpgradeType = PlayerManager.Instance.CurrentUpgradeType;
        data.playerPosition = PlayerManager.Instance.GetCurrentPlayer().transform.position; // 현재 플레이어의 위치와 회전 저장
        data.playerRotation = PlayerManager.Instance.GetCurrentPlayer().transform.rotation;
        data.currentMaxHP = PlayerManager.Instance.MaxHP;
        data.currentAttackDamage = PlayerManager.Instance.AttackDamage;
        data.currentMoveSpeed = PlayerManager.Instance.MoveSpeed;
        data.isDashUpgradeUnlocked = PlayerManager.Instance.IsDashUpgradeUnlocked;
        data.savedHpIndex = Economy.Instance._savedHpIndex;
        data.savedDamageIndex = Economy.Instance._savedDamageIndex;
        data.savedMoveSpeedIndex = Economy.Instance._savedMoveSpeedIndex;

        // JSON으로 변환 후 저장
        string json = JsonUtility.ToJson(data);
        System.IO.File.WriteAllText(Application.persistentDataPath + "/savefile.json", json);

        Debug.Log("게임 저장 완료!(3초간 중복 세이브 방지됨) 위치: " + Application.persistentDataPath);

        // 연출용: 저장 완료 UI나 이펙트 실행
        FindAnyObjectByType<UISaveNotification>()?.ShowSaveNotification("게임 저장 완료!");
    }
}