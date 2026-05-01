using UnityEngine;
using UnityEngine.UI;

public class ButtonSound : MonoBehaviour
{
    public AudioClip clickSound;

    void Start()
    {
        GetComponent<Button>().onClick.AddListener(PlaySound);
    }

    void PlaySound()
    {
        if (clickSound != null)
        {
            GameObject tempAudio = new GameObject("TempAudio");
            AudioSource source = tempAudio.AddComponent<AudioSource>();
            source.clip = clickSound;
            source.Play();
            DontDestroyOnLoad(tempAudio);
            Destroy(tempAudio, clickSound.length + 0.1f);
        }
    }
}