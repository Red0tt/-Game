using UnityEngine;
using UnityEngine.SceneManagement;
public sealed class FanhuaReturnToMap : MonoBehaviour
{
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
 static void Bind(){SceneManager.sceneLoaded-=OnScene;SceneManager.sceneLoaded+=OnScene;}
 static void OnScene(Scene scene,LoadSceneMode mode)
 {if(scene.name!="FanhuaWorldMap" && Object.FindObjectOfType<FanhuaReturnToMap>()==null)new GameObject("Return to paper garden",typeof(FanhuaReturnToMap));}
 private void Update(){if(Input.GetKeyDown(KeyCode.Escape))
 {
  if (CampaignFlow.Instance != null && CampaignFlow.Instance.Room >= 0) {
   if (!CampaignFlow.Instance.Moving && CampaignFlow.Instance.Room > 0) SceneManager.LoadScene("StartMenu");
   return;
  }
  var exploration=Object.FindObjectOfType<FanhuaExplorationRoom>();
  if(exploration!=null)exploration.ReturnToMap();
  else SceneManager.LoadScene("FanhuaWorldMap");
 }}
}
