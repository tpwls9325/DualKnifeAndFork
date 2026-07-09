using UnityEngine;

public interface IChildTriggerReceiver
{
    void OnChildTriggerEnter(Collider childCollider, Collider other);
    void OnChildTriggerExit(Collider childCollider, Collider other);
}

public class ChildTriggerRelay : MonoBehaviour
{
    private IChildTriggerReceiver _receiver;
    private Collider _myCollider;

    private void Awake()
    {
        _myCollider = GetComponent<Collider>();
    }

    public void Initialize(IChildTriggerReceiver receiver)
    {
        _receiver = receiver;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_receiver == null)
            return;

        _receiver.OnChildTriggerEnter(_myCollider, other);
    }

    private void OnTriggerExit(Collider other)
    {
        if (_receiver == null)
            return;

        _receiver.OnChildTriggerExit(_myCollider, other);
    }
}
