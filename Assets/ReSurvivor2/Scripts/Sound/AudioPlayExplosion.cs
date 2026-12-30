using UnityEngine;

/// <summary>
/// インフィルコード
/// 爆発の音を鳴らす
/// 何種類かの音からランダムに1つ選んで鳴らし、鳴り終わったら自分で消える（遠い爆発ほど、こもった音にする）
/// </summary>
public class AudioPlayExplosion : MonoBehaviour
{
	[Header("音")]
	[Tooltip("爆発の音。この中からランダムに1つ選んで鳴らす（毎回同じ音だと、作り物に聞こえるため）")]
	[SerializeField] AudioClip[] audioClips;
	[Tooltip("爆発の音を鳴らす AudioSource")]
	[SerializeField] AudioSource audioSource;

	[Header("遠い爆発を、こもった音にする")]
	[Tooltip("高い音を削って、こもった音にするフィルター")]
	[SerializeField] AudioLowPassFilter audioLowPassFilter;
	[Tooltip("この距離（m）までの爆発は、こもらせない")]
	[SerializeField] float clearDistance = 15.0f;
	[Tooltip("この距離（m）より遠い爆発は、一番こもった音にする")]
	[SerializeField] float muffledDistance = 100.0f;
	[Tooltip("近い爆発で残す音の高さの上限（Hz）。22000 だと、何も削らない")]
	[SerializeField] float clearCutoffFrequency = 22000.0f;
	[Tooltip("遠い爆発で残す音の高さの上限（Hz）。小さいほど、こもって聞こえる")]
	[SerializeField] float muffledCutoffFrequency = 2000.0f;

	/// <summary>
	/// 生成された時に、音を1つ選んで鳴らす
	/// </summary>
	void Start()
	{
		ApplyMuffle();

		//何種類かの音から、ランダムに1つ選んで鳴らす
		AudioClip audioClip = audioClips[Random.Range(0, audioClips.Length)];
		audioSource.PlayOneShot(audioClip);
	}

	/// <summary>
	/// 更新処理
	/// </summary>
	void Update()
	{
		//音が鳴り終わったら、自分を消す
		if (audioSource.isPlaying == false)
		{
			Destroy(this.gameObject);
		}
	}

	/// <summary>
	/// カメラ（音を聞く位置）から遠いほど高い音を削って、こもった音にする
	/// </summary>
	void ApplyMuffle()
	{
		//カメラから爆発までの距離（m）
		float distance = Vector3.Distance(Camera.main.transform.position, this.transform.position);
		//こもらせる割合（0 = そのままの音、1 = 一番こもった音）
		float muffleRate = Mathf.InverseLerp(clearDistance, muffledDistance, distance);
		audioLowPassFilter.cutoffFrequency = Mathf.Lerp(clearCutoffFrequency, muffledCutoffFrequency, muffleRate);
	}
}
