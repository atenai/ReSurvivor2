using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// スケルトンコード
/// ガンビューファサード
/// MVPパターンのView担当
/// </summary>
[System.Serializable]
public class GunViewFacade
{
	[Header("ハンドガン")]
	[Tooltip("ハンドガンビュー")]
	[SerializeField] HandGunView handGunView;
	public HandGunView HandGunView => handGunView;

	[Header("アサルトライフル")]
	[Tooltip("アサルトライフルのビュー")]
	[SerializeField] AssaultRifleView assaultRifleView;
	public AssaultRifleView AssaultRifleView => assaultRifleView;

	[Header("ショットガンビュー")]
	[Tooltip("ショットガンのビュー")]
	[SerializeField] ShotGunView shotGunView;
	public ShotGunView ShotGunView => shotGunView;

	/// <summary>
	/// 銃の種類から、右手に持っている銃のモデルを探す
	/// </summary>
	/// <param name="gunTYPE">銃の種類</param>
	/// <returns>銃のモデル（前向きが銃身、上向きが銃の上側。見つからなかった場合はnull）</returns>
	public Transform FindGunModelTransform(EnumManager.GunTYPE gunTYPE)
	{
		switch (gunTYPE)
		{
			case EnumManager.GunTYPE.HandGun:
				return handGunView.GetHandGunModel.transform;
			case EnumManager.GunTYPE.AssaultRifle:
				return assaultRifleView.GetAssaultRifleModel.transform;
			case EnumManager.GunTYPE.ShotGun:
				return shotGunView.GetShotGunModel.transform;
		}
		return null;
	}

	/// <summary>
	/// 銃の種類から、体のしまう場所に付けている銃のモデルを探す（ハンドガンは右太もものホルスター、アサルトライフルは左の腰、ショットガンは背中）
	/// </summary>
	/// <param name="gunTYPE">銃の種類</param>
	/// <returns>しまってある銃のモデル（見つからなかった場合はnull）</returns>
	public Transform FindGunModelBodyDecorationTransform(EnumManager.GunTYPE gunTYPE)
	{
		switch (gunTYPE)
		{
			case EnumManager.GunTYPE.HandGun:
				return handGunView.GetHandGunModelBodyDecoration.transform;
			case EnumManager.GunTYPE.AssaultRifle:
				return assaultRifleView.GetAssaultRifleModelBodyDecoration.transform;
			case EnumManager.GunTYPE.ShotGun:
				return shotGunView.GetShotGunModelBodyDecoration.transform;
		}
		return null;
	}

	/// <summary>
	/// 銃のモデルを切り替え
	/// </summary>
	public void SwitchWeaponModel(EnumManager.GunTYPE gunTYPE)
	{
		handGunView.GetHandGunModel.SetActive(false);
		handGunView.GetHandGunModelBodyDecoration.SetActive(false);
		assaultRifleView.GetAssaultRifleModel.SetActive(false);
		assaultRifleView.GetAssaultRifleModelBodyDecoration.SetActive(false);
		shotGunView.GetShotGunModel.SetActive(false);
		shotGunView.GetShotGunModelBodyDecoration.SetActive(false);

		switch (gunTYPE)
		{
			case EnumManager.GunTYPE.HandGun:
				handGunView.GetHandGunModel.SetActive(true);
				assaultRifleView.GetAssaultRifleModelBodyDecoration.SetActive(true);
				shotGunView.GetShotGunModelBodyDecoration.SetActive(true);
				break;
			case EnumManager.GunTYPE.AssaultRifle:
				handGunView.GetHandGunModelBodyDecoration.SetActive(true);
				assaultRifleView.GetAssaultRifleModel.SetActive(true);
				shotGunView.GetShotGunModelBodyDecoration.SetActive(true);
				break;
			case EnumManager.GunTYPE.ShotGun:
				handGunView.GetHandGunModelBodyDecoration.SetActive(true);
				assaultRifleView.GetAssaultRifleModelBodyDecoration.SetActive(true);
				shotGunView.GetShotGunModel.SetActive(true);
				break;
		}
	}

	/// <summary>
	/// 撃った銃の、撃った時の見た目と音を出す
	/// </summary>
	/// <param name="gunTYPE">撃った銃の種類</param>
	public void Fire(EnumManager.GunTYPE gunTYPE)
	{
		switch (gunTYPE)
		{
			case EnumManager.GunTYPE.HandGun:
				handGunView.HandGunFire();
				break;
			case EnumManager.GunTYPE.AssaultRifle:
				assaultRifleView.AssaultRifleFire();
				break;
			case EnumManager.GunTYPE.ShotGun:
				shotGunView.ShotGunFire();
				break;
		}
	}

	/// <summary>
	/// リロードを始めた銃の、リロードSEを鳴らす
	/// （ショットガンは弾を1発ずつ込めるので、リロードを始めた時には鳴らさず、弾を込めるたび・弾を送り込んだ時に鳴らす）
	/// </summary>
	/// <param name="gunTYPE">リロードを始めた銃の種類</param>
	public void ReloadStartSE(EnumManager.GunTYPE gunTYPE)
	{
		switch (gunTYPE)
		{
			case EnumManager.GunTYPE.HandGun:
				handGunView.HandGunReloadSE();
				break;
			case EnumManager.GunTYPE.AssaultRifle:
				assaultRifleView.AssaultRifleReloadSE();
				break;
		}
	}

	/// <summary>
	/// 弾を送り込む銃の、スライドやボルトが閉まるSEを鳴らす
	/// </summary>
	/// <param name="gunTYPE">弾を送り込む銃の種類</param>
	public void ChamberSE(EnumManager.GunTYPE gunTYPE)
	{
		switch (gunTYPE)
		{
			case EnumManager.GunTYPE.HandGun:
				handGunView.HandGunSlideSE();
				break;
			case EnumManager.GunTYPE.AssaultRifle:
				assaultRifleView.AssaultRifleBoltSE();
				break;
			case EnumManager.GunTYPE.ShotGun:
				shotGunView.ShotGunReloadSE();
				break;
		}
	}
}
