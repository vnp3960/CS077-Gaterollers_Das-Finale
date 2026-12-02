using UnityEngine;
using TMPro;

public class TitleWave : MonoBehaviour
{
    public float waveSpeed = 2.2f;
    public float waveHeight = 5f;
    public float waveDensity = 0.025f;

    private TMP_Text titleText;
    private RectTransform[] childPaws;
    private Vector2[] childStartPositions;

    void Start()
    {
        titleText = GetComponent<TMP_Text>();

        // Grab PawO and PawO_Border so they ride the exact same wave
        int count = transform.childCount;
        childPaws = new RectTransform[count];
        childStartPositions = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            childPaws[i] = transform.GetChild(i).GetComponent<RectTransform>();
            if (childPaws[i] != null)
                childStartPositions[i] = childPaws[i].anchoredPosition;
        }
    }

    void Update()
    {
        if (titleText == null) return;

        titleText.ForceMeshUpdate();
        TMP_TextInfo textInfo = titleText.textInfo;

        for (int i = 0; i < textInfo.characterCount; i++)
        {
            TMP_CharacterInfo charInfo = textInfo.characterInfo[i];
            if (!charInfo.isVisible) continue;

            int matIndex = charInfo.materialReferenceIndex;
            int vertIndex = charInfo.vertexIndex;
            Vector3[] vertices = textInfo.meshInfo[matIndex].vertices;

            float centerX = (vertices[vertIndex].x + vertices[vertIndex + 2].x) * 0.5f;
            float offsetY = Mathf.Sin(Time.time * waveSpeed + centerX * waveDensity) * waveHeight;

            for (int j = 0; j < 4; j++)
                vertices[vertIndex + j].y += offsetY;
        }

        for (int i = 0; i < textInfo.meshInfo.Length; i++)
        {
            textInfo.meshInfo[i].mesh.vertices = textInfo.meshInfo[i].vertices;
            titleText.UpdateGeometry(textInfo.meshInfo[i].mesh, i);
        }

        for (int i = 0; i < childPaws.Length; i++)
        {
            if (childPaws[i] == null) continue;
            float offsetY = Mathf.Sin(Time.time * waveSpeed + childStartPositions[i].x * waveDensity) * waveHeight;
            childPaws[i].anchoredPosition = childStartPositions[i] + new Vector2(0f, offsetY);
        }
    }
}