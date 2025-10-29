using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/* **************************************************************************
* 
* This script is phase 1 of the minigame FUZZ BUZZ, which is an adaptation
* to teach players about fuzzign in cybersecurity about file upload fuzzing.
*
* ************************************************************************/

public class MultiplierTag : MonoBehaviour
{
    public float value; 
    public GameObject ownerFileBox;  
}

public class FuzzbuzzPhase1FileCore : MonoBehaviour
{
    // Sprite and box list information
    [SerializeField] List<Texture2D> textures;
    private List<Sprite> finalSprites;
    [SerializeField] List<GameObject> imageBoxes;
    private List<string> endings;

    // Minigame Helper
    private MinigameManager helper;

    // Keeping track of local variables needed across methods
    private int uploadValue = 10;
    private float currentMultiply = 0;
    private bool enableButtonClicking = false;
    private GameObject boxTracker = null;
    private int imageIndex = -1;
    private Dictionary<GameObject, int> lastIndexByBox = new Dictionary<GameObject, int>();

    #region Start/Middle/End General Methods and Helpers

    /// <summary>
    /// Set up the helper, convert textures to sprites,
    /// and add photo endings to the list
    /// </summary>
    void Start()
    {
        helper = GameObject.FindObjectOfType<MinigameManager>();
        helper.SetCamera();
        helper.UpdateTimerText();
        helper.UpdateScoreText();

        finalSprites = new List<Sprite>();

        endings = new List<string>();
        endings.Add(".png");
        endings.Add(".gif");
        endings.Add(".svg");
        endings.Add(".jpg");
        endings.Add(".jpeg");
        endings.Add(".tiff");
        endings.Add(".raw");
        endings.Add(".bmp");
        endings.Add(".ico");
        endings.Add(".apng");

        foreach(Texture2D t in textures)
        {
            finalSprites.Add(ConvertToSprite(t));
        }
    }



    /// <summary>
    /// Run the game if the timer is started and enable button clicking
    /// on the buttons due to them starting as interactable = false
    /// </summary>
    void Update()
    {
        if (helper.GetPhase() == "file")
        {
            if (helper.GetTimer() && !enableButtonClicking)
            {
                enableButtonClicking = true;

                foreach (GameObject box in imageBoxes)
                {
                    box.transform.GetChild(0).GetComponent<Button>().interactable = enableButtonClicking;
                    UpdateBox(box);
                }
            }

        }
    }

    /// <summary>
    /// Convert images to sprite
    /// </summary>
    /// <param name="texture"></param>
    /// <returns></returns>
    private Sprite ConvertToSprite(Texture2D texture)
    {
        return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.zero);
    }

    #endregion

    #region Clicking either box or multiplier

    /// <summary>
    /// Generate a random image that ISN'T the image it was prior
    /// Set the filebox sprite to the new image as well as the text to have the
    /// image name and a random custom ending.
    /// 
    /// Finally, roll for multiplier popup chance.
    /// </summary>
    /// <param name="fileBox"></param>
    public void UpdateBox(GameObject fileBox)
    {
        if (finalSprites == null || finalSprites.Count == 0)
        {
            Debug.LogWarning("UpdateBox: no sprites available.");
            return;
        }

        int priorIndex = -1;
        if (lastIndexByBox.TryGetValue(fileBox, out var prior))
            priorIndex = prior;

        int newIndex = (finalSprites.Count == 1) ? 0 : priorIndex;

        if (finalSprites.Count > 1)
        {
            do { newIndex = Random.Range(0, finalSprites.Count); }
            while (newIndex == priorIndex);
        }

        lastIndexByBox[fileBox] = newIndex;

        var img = fileBox.transform.GetChild(0).GetComponent<Image>();
        var label = fileBox.transform.GetChild(1).GetComponent<TextMeshProUGUI>();

        if (img != null) img.sprite = finalSprites[newIndex];
        if (label != null) label.text = textures[newIndex].name + endings[Random.Range(0, endings.Count)];

        var multObj = fileBox.transform.GetChild(2).gameObject;
        RollForMultiplier(multObj, fileBox);
    }

    /// <summary>
    /// Update image if the image is clicked on with no multiplier 
    /// Then, update the box to a new image.
    /// </summary>
    /// <param name="fileBox"></param>
    public void UploadImage(GameObject fileBox)
    {
        helper.UpdateScore(uploadValue);
        UpdateBox(fileBox);
    }

    #endregion

    #region Multiplier 

    /// <summary>
    /// Roll randomly for a chance to get a multiplier
    /// </summary>
    /// <param name="multiplyerObj">Multiplier circle to update</param>
    /// <returns></returns>
    private bool RollForMultiplier(GameObject multiplierObj, GameObject ownerFileBox)
    {
        int rollRandom = Random.Range(0, 101); // 0..100
        float chosen = 0f;

        if (rollRandom >= 25 && rollRandom <= 50) chosen = 1.5f;
        else if (rollRandom >= 80 && rollRandom <= 100) chosen = 2f;

        var tag = multiplierObj.GetComponent<MultiplierTag>();
        if (tag == null) tag = multiplierObj.AddComponent<MultiplierTag>();
        tag.value = chosen;
        tag.ownerFileBox = ownerFileBox;

        if (chosen > 0f)
        {
            StartCoroutine(ShowMultiplierForSeconds(multiplierObj, chosen, 2));
            return true;
        }
        else
        {
            multiplierObj.SetActive(false);
            return false;
        }
    }

    IEnumerator ShowMultiplierForSeconds(GameObject multiplierObj, float value, int seconds)
    {
        if (multiplierObj == null) yield break;

        multiplierObj.SetActive(true);
        var txt = multiplierObj.transform.GetChild(1).GetComponent<TextMeshProUGUI>();
        if (txt != null) txt.text = value.ToString();

        yield return new WaitForSeconds(seconds);

        if (multiplierObj != null && multiplierObj.activeInHierarchy)
            multiplierObj.SetActive(false);
    }

    /// <summary>
    /// Wait x amount of time and if not pressed within that time remove the multiplier circle
    /// </summary>
    /// <param name="seconds">Seconds to wait</param>
    /// <param name="multiply">How much to multiply by</param>
    /// <returns></returns>
    IEnumerator WaitTime(int seconds, GameObject multiply)
    {
        multiply.SetActive(true);

        multiply.transform.GetChild(1).GetComponent<TextMeshProUGUI>().text = currentMultiply.ToString();

        yield return new WaitForSeconds(seconds);

        if(multiply.activeInHierarchy == true)
        {
            multiply.SetActive(false);
        }
 
    }

    /// <summary>
    /// If the multiplier circle is pressed (OnClick), add the multiplier
    /// </summary>
     public void MultiplyPress()
    {
        var go = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
        if (go == null) return;

        var tag = go.GetComponent<MultiplierTag>();
        if (tag == null || tag.ownerFileBox == null || tag.value <= 0f)
        {
            Debug.LogWarning("MultiplyPress: invalid tag or owner.");
            return;
        }

        helper.UpdateScore(Mathf.RoundToInt(uploadValue * tag.value));

        go.SetActive(false);
        UpdateBox(tag.ownerFileBox);
    }
    #endregion
}
