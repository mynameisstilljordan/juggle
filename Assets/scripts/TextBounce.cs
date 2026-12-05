using TMPro;
using UnityEngine;

/// <summary>
/// Makes each character of a TextMesh Pro text hop in a gentle wave.
/// Replaces the Text Animator "bounce" effect the menus used.
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class TextBounce : MonoBehaviour
{
    [Tooltip("Hop height as a fraction of the font size.")]
    [SerializeField] float amplitude = 0.08f;
    [Tooltip("Hops per second.")]
    [SerializeField] float frequency = 1f;
    [Tooltip("Phase delay between neighbouring characters, in cycles.")]
    [SerializeField] float waveSize = 0.08f;

    TMP_Text _text;
    Vector3[][] _restVertices;
    bool _dirty = true, _rebuilding;

    void Awake() => _text = GetComponent<TMP_Text>();

    void OnEnable()
    {
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
        _dirty = true;
    }

    void OnDisable()
    {
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
        if (_text != null) _text.ForceMeshUpdate();
    }

    void OnTextChanged(Object changed)
    {
        if (!_rebuilding && changed == _text) _dirty = true;
    }

    void LateUpdate()
    {
        if (_dirty) CacheRestPose();

        TMP_TextInfo info = _text.textInfo;
        if (info.characterCount == 0) return;

        float height = amplitude * _text.fontSize;
        float time = Time.unscaledTime * frequency;

        for (int i = 0; i < info.characterCount; i++)
        {
            TMP_CharacterInfo c = info.characterInfo[i];
            if (!c.isVisible) continue;

            float phase = Mathf.Repeat(time - i * waveSize, 1f);
            Vector3 offset = new Vector3(0f, height * Mathf.Sin(phase * Mathf.PI), 0f);

            Vector3[] rest = _restVertices[c.materialReferenceIndex];
            Vector3[] verts = info.meshInfo[c.materialReferenceIndex].vertices;
            for (int v = 0; v < 4; v++) verts[c.vertexIndex + v] = rest[c.vertexIndex + v] + offset;
        }

        for (int m = 0; m < info.meshInfo.Length; m++)
        {
            if (info.meshInfo[m].mesh == null) continue;
            info.meshInfo[m].mesh.vertices = info.meshInfo[m].vertices;
            _text.UpdateGeometry(info.meshInfo[m].mesh, m);
        }
    }

    void CacheRestPose()
    {
        _rebuilding = true;
        _text.ForceMeshUpdate();
        _rebuilding = false;
        _dirty = false;

        TMP_MeshInfo[] meshes = _text.textInfo.meshInfo;
        if (_restVertices == null || _restVertices.Length != meshes.Length) _restVertices = new Vector3[meshes.Length][];
        for (int m = 0; m < meshes.Length; m++)
        {
            Vector3[] src = meshes[m].vertices;
            if (src == null) { _restVertices[m] = System.Array.Empty<Vector3>(); continue; }
            if (_restVertices[m] == null || _restVertices[m].Length != src.Length) _restVertices[m] = new Vector3[src.Length];
            System.Array.Copy(src, _restVertices[m], src.Length);
        }
    }
}
