using UnityEditor;
using UnityEngine;
using ProjectRac.Interaction;
using ProjectRac.UI;

namespace ProjectRac.Editor.UI
{
    [CustomEditor(typeof(SecondFloorArrivalTrigger))]
    public class SecondFloorArrivalTriggerEditor : UnityEditor.Editor
    {
        private SerializedProperty _visualNovelUI;
        private SerializedProperty _arrivalDialogues;

        private bool _showConfig = true;
        private GUIStyle _textAreaStyle;

        private void OnEnable()
        {
            _visualNovelUI = serializedObject.FindProperty("visualNovelUI");
            _arrivalDialogues = serializedObject.FindProperty("arrivalDialogues");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            if (_textAreaStyle == null) _textAreaStyle = new GUIStyle(EditorStyles.textArea) { wordWrap = true };

            EditorGUILayout.LabelField("Chegada ao 2o Andar — Visual Novel", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Dispara uma unica vez quando o jogador chega ao 2o andar pela primeira vez, exibindo os dialogos abaixo no mesmo estilo Visual Novel dos demais encontros.",
                MessageType.Info);

            DrawDialogueHeader();
            EditorGUILayout.Space(4f);
            DrawDialogueCards();
            EditorGUILayout.Space(6f);

            _showConfig = EditorGUILayout.Foldout(_showConfig, "Configuracoes de Referencia", true, EditorStyles.foldoutHeader);
            if (_showConfig)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(_visualNovelUI);
                EditorGUI.indentLevel--;
            }

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawDialogueHeader()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            int cur = _arrivalDialogues.arraySize;
            int next = Mathf.Clamp(EditorGUILayout.IntField("Quantidade de Dialogos", cur), 0, 50);
            if (next != cur) Resize(next);

            if (GUILayout.Button("+ Adicionar", GUILayout.Width(86f))) Resize(_arrivalDialogues.arraySize + 1);
            GUI.enabled = _arrivalDialogues.arraySize > 0;
            if (GUILayout.Button("- Remover", GUILayout.Width(80f))) Resize(_arrivalDialogues.arraySize - 1);
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
        }

        private void DrawDialogueCards()
        {
            for (int i = 0; i < _arrivalDialogues.arraySize; i++)
            {
                SerializedProperty item = _arrivalDialogues.GetArrayElementAtIndex(i);
                SerializedProperty speaker = item.FindPropertyRelative("speakerName");
                SerializedProperty color = item.FindPropertyRelative("speakerNameColor");
                SerializedProperty text = item.FindPropertyRelative("text");
                SerializedProperty sprite = item.FindPropertyRelative("characterSprite");
                SerializedProperty slot = item.FindPropertyRelative("slot");
                SerializedProperty keep = item.FindPropertyRelative("keepOtherCharacters");
                SerializedProperty flip = item.FindPropertyRelative("flipHorizontal");
                SerializedProperty voice = item.FindPropertyRelative("voiceClip");

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"Dialogo {i + 1}", EditorStyles.boldLabel);
                GUI.enabled = i > 0;
                if (GUILayout.Button("Subir", GUILayout.Width(48f))) _arrivalDialogues.MoveArrayElement(i, i - 1);
                GUI.enabled = i < _arrivalDialogues.arraySize - 1;
                if (GUILayout.Button("Descer", GUILayout.Width(54f))) _arrivalDialogues.MoveArrayElement(i, i + 1);
                GUI.enabled = true;
                if (GUILayout.Button("X", GUILayout.Width(24f)))
                {
                    _arrivalDialogues.DeleteArrayElementAtIndex(i);
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.EndVertical();
                    break;
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.LabelField("Texto do Dialogo");
                text.stringValue = EditorGUILayout.TextArea(text.stringValue, _textAreaStyle, GUILayout.MinHeight(50f));

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PropertyField(speaker, new GUIContent("Nome (opcional)"));
                EditorGUILayout.PropertyField(color, GUIContent.none, GUILayout.Width(54f));
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.PropertyField(sprite, new GUIContent("Sprite do Personagem"));
                EditorGUILayout.PropertyField(slot, new GUIContent("Posicao na Tela"));

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PropertyField(keep, new GUIContent("Manter Outros Sprites"));
                EditorGUILayout.PropertyField(flip, new GUIContent("Espelhar X"));
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.PropertyField(voice, new GUIContent("Som da Fala (opcional)"));
                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(2f);
            }
        }

        private void Resize(int targetSize)
        {
            int oldSize = _arrivalDialogues.arraySize;
            _arrivalDialogues.arraySize = targetSize;
            for (int i = oldSize; i < targetSize; i++)
            {
                SerializedProperty e = _arrivalDialogues.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("speakerName").stringValue = "";
                e.FindPropertyRelative("speakerNameColor").colorValue = Color.white;
                e.FindPropertyRelative("text").stringValue = "";
                e.FindPropertyRelative("characterSprite").objectReferenceValue = null;
                e.FindPropertyRelative("slot").enumValueIndex = (int)CharacterSlot.Left;
                e.FindPropertyRelative("keepOtherCharacters").boolValue = false;
                e.FindPropertyRelative("flipHorizontal").boolValue = false;
                e.FindPropertyRelative("voiceClip").objectReferenceValue = null;
            }
        }
    }
}
