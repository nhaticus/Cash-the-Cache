using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField] AudioMixer audioMixer;

    [SerializeField] EventSystem eventSystem;
    [HideInInspector] public GameObject prevButton; // remember which button when renabling main menu

    private void Start()
    {
        // set master, music, and sfx volume
        AudioSettingsData audioData = DataSystem.SettingsData.audio;

        audioMixer.SetFloat("Master", Mathf.Log10(audioData.masterVolume) * 20f);
        audioMixer.SetFloat("Music", Mathf.Log10(audioData.musicVolume) * 20f);
        audioMixer.SetFloat("SFX", Mathf.Log10(audioData.sfxVolume) * 20f);
    }

    public void SwitchScene(string gameScene)
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(gameScene);
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    public void MenuRememberButton(GameObject button)
    {
        prevButton = button;
    }

}
