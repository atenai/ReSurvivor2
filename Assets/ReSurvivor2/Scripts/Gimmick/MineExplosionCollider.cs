using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cinemachine;
using Unity.VisualScripting;

/// <summary>
/// スケルトンコード
/// 地雷の爆発コライダー
/// </summary>
public class MineExplosionCollider : MonoBehaviour
{
	[Tooltip("ダメージ")]
	[SerializeField] int damage = 50;
	[Tooltip("爆発範囲")]
	[SerializeField] float explosionRangeScale = 3.0f;
	float localScale = 1.0f;
	[Tooltip("爆発範囲拡大スピード")]
	[SerializeField] float rangeSpeed = 2.0f;
	[Tooltip("シネマシーンインパルス")]
	[SerializeField] private CinemachineImpulseSource cinemachineImpulseSource;
	[Tooltip("プレイヤーの攻撃による爆発か？（敵のグレネードやドローンの爆発はfalseのまま）")]
	bool isPlayerAttack = false;

	void Start()
	{
		localScale = explosionRangeScale;
		this.transform.localScale = new Vector3(localScale, localScale, localScale);
	}

	/// <summary>
	/// プレイヤーの攻撃による爆発にする
	/// </summary>
	public void SetPlayerAttack()
	{
		isPlayerAttack = true;
	}

	void FixedUpdate()
	{
		//ExplosionRangeExpansion();
	}

	/// <summary>
	/// 爆発範囲拡大
	/// </summary>
	void ExplosionRangeExpansion()
	{
		localScale = localScale + (Time.deltaTime * rangeSpeed);
		this.transform.localScale = new Vector3(localScale, localScale, localScale);
	}

	void OnTriggerEnter(Collider collider)
	{
		if (collider.gameObject.CompareTag("Enemy") || collider.gameObject.CompareTag("FlyingEnemy") || collider.gameObject.CompareTag("GroundEnemy"))
		{
			//ダメージ
			IEnemy enemy = collider.transform.GetComponent<IEnemy>();
			if (enemy != null)
			{
				bool isKill = enemy.GetHitPoint().Damage(damage);
				if (isKill == true && isPlayerAttack == true)
				{
					//敵を倒した瞬間に画面のフチを光らせる
					ScreenUIManagerPresenter.SingletonInstance.ShowKillFlash();
				}
			}
		}

		if (collider.CompareTag("Player"))
		{
			PlayerManagerPresenter.SingletonInstance.PlayerModel.HP.Damage(damage);
			CameraShaker();
		}
	}

	/// <summary>
	/// プレイヤーにダメージを与えた際にカメラを揺らす
	/// </summary>
	void CameraShaker()
	{
		cinemachineImpulseSource.GenerateImpulse();
	}
}
