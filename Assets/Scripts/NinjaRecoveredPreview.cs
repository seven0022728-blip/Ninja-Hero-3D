using UnityEngine;
public class NinjaRecoveredPreview : MonoBehaviour {
    public string entityId,entityName,importNote;
    public string[] states,clipNames,jutsuLabels,jutsuStates;
    Vector2 scroll; bool showJutsu=true; Animator animator;
    void Start(){animator=GetComponent<Animator>();}
    void OnGUI(){
        if(!Application.isPlaying)return;
        GUILayout.BeginArea(new Rect(10,10,Mathf.Min(350,Screen.width*.48f),Mathf.Max(100,Screen.height-20)),GUI.skin.box);
        GUILayout.Label(entityName+" ["+entityId+"]");GUILayout.Label(importNote);
        if(animator==null){GUILayout.Label("Sem animação integrada neste modelo.");GUILayout.EndArea();return;}
        showJutsu=GUILayout.Toggle(showJutsu,"Exibir candidatos de jutsu");
        scroll=GUILayout.BeginScrollView(scroll);
        if(showJutsu&&jutsuStates!=null)for(int i=0;i<jutsuStates.Length;i++)if(GUILayout.Button(jutsuLabels[i]))animator.Play(jutsuStates[i],0,0f);
        GUILayout.Label("Clipes disponíveis");
        if(states!=null)for(int i=0;i<states.Length;i++)if(GUILayout.Button(clipNames[i]))animator.Play(states[i],0,0f);
        GUILayout.EndScrollView();GUILayout.EndArea();
    }
}
