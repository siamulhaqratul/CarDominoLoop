using System;
using System.Collections;

using DG.Tweening;

using Sirenix.OdinInspector;

using TMPro;

using UnityEngine;

[Serializable]
public class TextLetterAnimationData
{
    public float punchScaleAmount = 1.5f;
    public float punchRotateAmount = 15f;
    public float duration = 0.75f;
    public float delayBetweenLetters = 0.02f;
    public int vibrato = 1;

    [Title("Looping Properties")]
    public bool loop;
    [ShowIf("loop", true)]
    public float _delay = 3;
}

[RequireComponent(typeof(TextMeshProUGUI))]
public class RTLetterAnimator : MonoBehaviour
{
    private TMP_Text title;
    private TMP_MeshInfo[] m_CachedMeshInfo; // Holds the unmodified base text layout

    [Title("Animation Settings")]
    [SerializeField] TextLetterAnimationData animationData;

    Coroutine _coroutine;

    private void OnEnable()
    {
        title = GetComponent<TextMeshProUGUI>();
    }

    public void StartAnimation(TextLetterAnimationData currentAniamtionData = null, Action onComplete = null)
    {
        if (currentAniamtionData == null) currentAniamtionData = animationData;
        title.transform.DOKill();
        if (_coroutine != null) StopCoroutine(_coroutine);
        _coroutine = StartCoroutine(AnimateLettersRoutine(currentAniamtionData, onComplete));
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(1))
        {
            StartAnimation();
        }
    }

    IEnumerator AnimateLettersRoutine(TextLetterAnimationData currentAniamtionData, Action onComplete = null)
    {
        // 1. Force the mesh to build and capture its absolute default structure
        title.ForceMeshUpdate();
        TMP_TextInfo textInfo = title.textInfo;

        // Save a deep copy of the original vertex layouts
        m_CachedMeshInfo = textInfo.CopyMeshInfoVertexData();

        int characterCount = textInfo.characterCount;

        for (int i = 0; i < characterCount; i++)
        {
            if (!textInfo.characterInfo[i].isVisible) continue;

            StartCoroutine(AnimateSingleLetter(currentAniamtionData, i));
            yield return new WaitForSeconds(currentAniamtionData.delayBetweenLetters);
        }
        onComplete?.Invoke();
        if (currentAniamtionData.loop)
        {
            yield return new WaitForSeconds(currentAniamtionData._delay);
            StartAnimation(currentAniamtionData);
        }
    }

    IEnumerator AnimateSingleLetter(TextLetterAnimationData currentAniamtionData, int charIndex)
    {
        TMP_TextInfo textInfo = title.textInfo;
        float elapsed = 0f;

        while (elapsed < currentAniamtionData.duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / currentAniamtionData.duration;

            // Decay Wave Math
            float decay = 1f - t;
            float wave = Mathf.Sin(t * currentAniamtionData.vibrato * Mathf.PI * 2);

            float scaleFactor = currentAniamtionData.punchScaleAmount * decay * wave;
            float rotationFactor = currentAniamtionData.punchRotateAmount * decay * wave;

            TMP_CharacterInfo charInfo = textInfo.characterInfo[charIndex];
            int materialIndex = charInfo.materialReferenceIndex;
            int vertexIndex = charInfo.vertexIndex;

            // 2. ALWAYS read from the pristine, unmodified cache array
            Vector3[] sourceVertices = m_CachedMeshInfo[materialIndex].vertices;

            // 3. Write into the live active textInfo render destination array
            Vector3[] destinationVertices = textInfo.meshInfo[materialIndex].vertices;

            // Calculate center using the static cached positions
            Vector3 letterCenter = GetLetterCenter(sourceVertices, vertexIndex);

            Matrix4x4 transformationMatrix = Matrix4x4.TRS(
                letterCenter,
                Quaternion.Euler(0, 0, rotationFactor),
                Vector3.one * (1f + scaleFactor)
            ) * Matrix4x4.Translate(-letterCenter);

            // Mutate the 4 vertices of this specific character quad
            for (int v = 0; v < 4; v++)
            {
                destinationVertices[vertexIndex + v] = transformationMatrix.MultiplyPoint3x4(sourceVertices[vertexIndex + v]);
            }

            // 4. Update the actual mesh graphics system and tell TMPro to redraw
            for (int i = 0; i < textInfo.meshInfo.Length; i++)
            {
                textInfo.meshInfo[i].mesh.vertices = textInfo.meshInfo[i].vertices;
                title.UpdateGeometry(textInfo.meshInfo[i].mesh, i);
            }

            yield return null;
        }
    }

    Vector3 GetLetterCenter(Vector3[] vertices, int vertexIndex)
    {
        Vector3 bottomLeft = vertices[vertexIndex + 0];
        Vector3 topLeft = vertices[vertexIndex + 1];
        Vector3 topRight = vertices[vertexIndex + 2];
        Vector3 bottomRight = vertices[vertexIndex + 3];
        return (bottomLeft + topLeft + topRight + bottomRight) * 0.25f;
    }
}
