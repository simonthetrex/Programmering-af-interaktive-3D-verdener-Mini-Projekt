using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelSwitch : MonoBehaviour
{
    [SerializeField] private string levelToLoad;

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerHealth>() == null)
            return;

        if (string.IsNullOrWhiteSpace(levelToLoad))
        {
            Debug.LogWarning("LevelSwitch has no destination level assigned.", this);
            return;
        }

        SceneManager.LoadScene(levelToLoad);
    }
}
