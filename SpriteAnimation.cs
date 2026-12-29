using UnityEngine;

namespace UCHPropLib
{
    /// <summary>
    /// Plays sprites in a row on the SpriteRenderer of the same object. Load the frames with
    /// <see cref="SpriteLoader.SheetFromResource"/>.
    /// </summary>
    public sealed class SpriteAnimation : MonoBehaviour
    {
        public Sprite[] Frames = new Sprite[0];
        public float FramesPerSecond = 12f;
        public bool Loop = true;

        /// <summary>Removes the whole object after the last frame. For one-off effects, together with <see cref="Loop"/> = false.</summary>
        public bool DestroyWhenDone;

        private SpriteRenderer art;
        private float time;

        /// <summary>Adds an animation to the prop's (first) artwork, for use in <see cref="PropDefinition.Configure"/>.</summary>
        public static SpriteAnimation Add(SpriteRenderer art, Sprite[] frames, float framesPerSecond, bool loop = true)
        {
            SpriteAnimation animation = art.gameObject.AddComponent<SpriteAnimation>();
            animation.Frames = frames;
            animation.FramesPerSecond = framesPerSecond;
            animation.Loop = loop;
            art.sprite = frames[0];
            return animation;
        }

        /// <summary>Switches to other frames, or starts the current ones again.</summary>
        public void Play(Sprite[] frames = null)
        {
            Frames = frames ?? Frames;
            time = 0f;
            enabled = true;
            Show(0);
        }

        private void Awake() => art = GetComponent<SpriteRenderer>();

        private void Update()
        {
            if (Frames.Length == 0)
                return;
            time += Time.deltaTime;
            int frame = (int)(time * FramesPerSecond);
            if (Loop || frame < Frames.Length)
            {
                Show(frame % Frames.Length);
                return;
            }
            enabled = false;
            if (DestroyWhenDone)
                Destroy(gameObject);
        }

        private void Show(int frame)
        {
            if (art != null && Frames.Length > 0)
                art.sprite = Frames[frame];
        }
    }
}
