using UnityEngine;
using UnityEngine.SceneManagement;

// Internal diagnostic controls, not a replica of the original Partner interface.
public sealed class Hero10CloudValidation : MonoBehaviour
{
    public string presentation, entrance, idle, characterName;
    public string nextScene;
    public float presentationSeconds, entranceSeconds;
    Animator animator;
    float idleAt;
    bool waiting;
    void Start()
    {
        animator = GetComponent<Animator>();
        PlayThenIdle(presentation, presentationSeconds);
    }

    void PlayThenIdle(string state, float duration)
    {
        if (!animator || string.IsNullOrEmpty(state)) return;
        animator.Play(state, 0, 0f);
        idleAt = Time.time + Mathf.Max(.01f, duration);
        waiting = true;
    }
    void Update()
    {
        if (waiting && Time.time >= idleAt)
        {
            animator.Play(idle, 0, 0f);
            waiting = false;
        }
    }
    void OnGUI()
    {
        GUILayout.BeginArea(new Rect(12, 12, Mathf.Min(Screen.width - 24, 340), 200), GUI.skin.box);
        GUILayout.Label("Validacao interna - " + characterName);
        if (GUILayout.Button("Repetir apresentacao", GUILayout.Height(40)))
            PlayThenIdle(presentation, presentationSeconds);
        if (GUILayout.Button("Repetir entrada", GUILayout.Height(40)))
            PlayThenIdle(entrance, entranceSeconds);
        var sceneCount = SceneManager.sceneCountInBuildSettings;
        if (sceneCount > 0 && GUILayout.Button("Proximo personagem", GUILayout.Height(40)))
        {
            int index = string.IsNullOrEmpty(nextScene)
                ? (SceneManager.GetActiveScene().buildIndex + 1) % sceneCount
                : SceneUtility.GetBuildIndexByScenePath(nextScene);
            if (index >= 0)
                SceneManager.LoadScene(index);
        }
        GUILayout.EndArea();
    }
}
