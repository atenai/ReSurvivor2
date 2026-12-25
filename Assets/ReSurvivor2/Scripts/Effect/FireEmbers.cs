using UnityEngine;

/// <summary>
/// 火の粉：風に乗って舞う（風は、強くなったり弱くなったりする）
/// ※火元の上に置くプレハブ（FireEmbers）と、カメラのまわり一帯に舞うプレハブ（FireEmbers_Wide）で使う
/// </summary>
public class FireEmbers : MonoBehaviour
{
	[Tooltip("火の粉のパーティクル")]
	[SerializeField] ParticleSystem[] emberParticles;
	[Tooltip("風の向きと速さ（ワールド座標、m/秒）")]
	[SerializeField] Vector3 wind = new Vector3(0.9f, 0.0f, 0.4f);
	[Tooltip("風の強弱の大きさ（0 = いつも同じ強さ、1 = 無風から2倍の強さまで変わる）")]
	[Range(0.0f, 1.0f)]
	[SerializeField] float gustRate = 0.6f;
	[Tooltip("風の強弱が変わる速さ")]
	[SerializeField] float gustSpeed = 0.35f;
	[Tooltip("オン = カメラのまわりに出し続ける（あたり一帯に舞わせる時）")]
	[SerializeField] bool isFollowCamera = false;
	[Tooltip("カメラのまわりに出す時、火の粉を出す範囲の中心を、カメラの何 m 前に置くか")]
	[SerializeField] float followForward = 8.0f;

	Transform cameraTransform;
	[Tooltip("置いた場所の高さ（カメラを追いかける時も、この高さは変えない）")]
	float groundHeight = 0.0f;
	[Tooltip("風の強弱の始まりの位置（同じステージに複数置いても、同時に強くならないようにする）")]
	float gustOffset = 0.0f;

	[Tooltip("風の強弱の始まりの位置を選ぶ範囲")]
	const float GustOffsetRange = 100.0f;

	void Start()
	{
		groundHeight = transform.position.y;
		gustOffset = Random.Range(0.0f, GustOffsetRange);

		if (isFollowCamera && Camera.main != null)
		{
			cameraTransform = Camera.main.transform;
		}

		FollowCamera();
		UpdateWind();

		foreach (ParticleSystem emberParticle in emberParticles)
		{
			emberParticle.Play();
		}
	}

	void LateUpdate()
	{
		FollowCamera();
		UpdateWind();
	}

	/// <summary>
	/// 火の粉を出す範囲を、カメラの少し前へ動かす（すでに舞っている火の粉は動かない）
	/// </summary>
	void FollowCamera()
	{
		if (cameraTransform == null)
		{
			return;
		}

		Vector3 forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
		Vector3 position = cameraTransform.position + forward * followForward;
		position.y = groundHeight;
		transform.position = position;
	}

	/// <summary>
	/// 風の強さを変えて、舞っている火の粉をまとめて流す
	/// </summary>
	void UpdateWind()
	{
		float gust = Mathf.PerlinNoise(Time.time * gustSpeed, gustOffset);
		float strength = Mathf.Lerp(1.0f - gustRate, 1.0f + gustRate, gust);

		foreach (ParticleSystem emberParticle in emberParticles)
		{
			ParticleSystem.VelocityOverLifetimeModule velocity = emberParticle.velocityOverLifetime;
			velocity.xMultiplier = wind.x * strength;
			velocity.zMultiplier = wind.z * strength;
		}
	}
}
