using Alchemy.Inspector;
using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;
using Work.LCM._01_Scripts.Layer;

namespace Work.LCM._01_Scripts.Stage
{
	public class Stage : MonoBehaviour
	{
		[field: SerializeField] public GameObject StageRoot { get; private set; }
		[field: SerializeField] public Transform PlayerSpawnPoint { get; private set; }
		[field: SerializeField] public CinemachineCamera StageCamera { get; private set; }

#if UNITY_EDITOR
		[LabelText("Auto set stage informations")]
		[Button]
		private void AutoSetStageInfos()
		{
			StageRoot = gameObject;

			if (PlayerSpawnPoint == null)
			{
				Transform spawnPointTransform = transform.Find("SpawnPoint");
				if (spawnPointTransform == null)
					Debug.LogWarning("Spawn point not found. Please ensure a spawn point is added and its name is \"SpawnPoint\".");
				else
					PlayerSpawnPoint = spawnPointTransform;
			}

			if (StageCamera == null)
			{
				CinemachineCamera stageCamera = transform.GetComponentInChildren<CinemachineCamera>(true);
				if (stageCamera == null)
					Debug.LogWarning("Stage camera not found. Ensure a CinemachineCamera exists under this stage.");
				else
				{
					StageCamera = stageCamera;
					StageCamera.gameObject.SetActive(true);
				}
			}
		}


		[Header("Debug Only")]
		[SerializeField] private bool _checkRemove;

		[Button]
		private void RemoveAllObjects()
		{
			if (!_checkRemove)
			{
				Debug.LogWarning("If you really want to remove it, please check the checkbox");
				return;
			}

			HashSet<Transform> childTransforms = transform.GetComponentsInChildren<Transform>(false).ToHashSet();

			childTransforms.Remove(transform);
			childTransforms.Remove(StageRoot.transform);
			childTransforms.Remove(PlayerSpawnPoint);
			childTransforms.Remove(StageCamera.transform);

			childTransforms = childTransforms
				.Where(t => t.GetComponent<Layer.Layer>() == null)
				.ToHashSet();

			foreach (Transform childTransform in childTransforms)
			{
				if (childTransform == null)
					continue;
				DestroyImmediate(childTransform.gameObject);
			}

			GameObject defaultObject = new GameObject("DefaultObjects");
			defaultObject.transform.parent = transform;

			_checkRemove = false;
		}
#endif
	}
}
