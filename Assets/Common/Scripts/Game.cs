using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArtGame
{
    /// <summary>总控：每秒 60 个逻辑帧，按固定顺序推进所有对象，并负责命中顿帧和检查点。</summary>
    [DefaultExecutionOrder(-100)]
    public class Game : MonoBehaviour
    {
        public static Game I { get; private set; }
        [Tooltip("各关共用的动画和特效")] public ClipLibrary lib;
        [Tooltip("本关自己的动画，例如敌人")] public ClipLibrary levelLib;
        public Player player;
        public CameraRig cam;
        public WorldColor world;
        public Hud hud;
        public GameInput input;
        public LevelGoal goal;
        [Tooltip("检查点的横坐标，从左到右")] public float[] checkpoints = { 0f, 30f, 54.5f };

        /// <summary>测试用：为真时不自动推进，由测试调用 Step。</summary>
        [System.NonSerialized] public bool manual;
        public int TickCount { get; private set; }
        public Vector2 Checkpoint { get; private set; }
        int freeze;

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }
        void Start() { Checkpoint = player.transform.position; }

        void FixedUpdate() { if (!manual) Step(input.Consume()); }
        void LateUpdate() { if (!manual) Sync(Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime)); }

        public void HitStop(int ticks) { freeze = Mathf.Max(freeze, ticks); }

        public void Step(InputFrame f)
        {
            if (f.restart && !manual) { SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); return; }
            TickCount++;
            for (int i = 0; i < Entity.All.Count; i++) Entity.All[i].prev = Entity.All[i].pos;
            player.ReadInput(f);
            if (freeze > 0) freeze--;
            else
            {
                player.Tick();
                for (int i = Entity.All.Count - 1; i >= 0; i--)
                    if (i < Entity.All.Count && Entity.All[i] != player) Entity.All[i].Tick();
                if (player.Grounded) foreach (var x in checkpoints) if (player.pos.x >= x && x > Checkpoint.x) Checkpoint = new Vector2(x, 0);
            }
            world.Tick();
            cam.Tick();
            hud.Tick();
        }

        public void Sync(float a)
        {
            for (int i = 0; i < Entity.All.Count; i++) Entity.All[i].Sync(a);
            cam.Sync(a);
        }
    }
}
