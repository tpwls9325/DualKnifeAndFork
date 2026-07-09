public interface IInteractable
{
    void Interact();
    void Close();      // 멀어질 때 강제로 닫기 위함
    bool IsOpened { get; } // 현재 UI가 열려있는지 여부
}