namespace ArtGame
{
    /// <summary>一关的目标。每关各自实现：什么时候算完成，主角倒下后怎么重置。</summary>
    public abstract class LevelGoal : Entity
    {
        public abstract bool Cleared { get; }
        public abstract void ResetFight();
    }
}
