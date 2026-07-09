public interface IMonsterState
{
    void Enter(MonsterController controller);
    void Update(MonsterController controller);
    void Exit(MonsterController controller);
}