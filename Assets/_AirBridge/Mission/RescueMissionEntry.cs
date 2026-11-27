using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirBridge.Mission
{
    /// <summary>The full mission shares the authored flight scene and its terrain tiles.</summary>
    public sealed class RescueMissionEntry : MonoBehaviour
    {
        private IEnumerator Start()
        {
            yield return SceneManager.LoadSceneAsync("Part2Flight", LoadSceneMode.Additive);
            var flightScene = SceneManager.GetSceneByName("Part2Flight");
            SceneManager.SetActiveScene(flightScene);
            foreach (var root in flightScene.GetRootGameObjects())
                if (root.TryGetComponent<RescueScenario>(out var scenario))
                {
                    scenario.StartScenario();
                    yield break;
                }
            Debug.LogError("The flight scene is missing RescueScenario.");
        }
    }
}
