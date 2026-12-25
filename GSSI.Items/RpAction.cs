using GTA;
using GTA.Math;

namespace GSSI.Items;

public class RpAction
{
	public string Scenario;

	public string AnimDict;

	public string Anim;

	public float Duration;

	public string Prop;

	public Vector3 PropPos;

	public Vector3 PropRot;

	public Bone PropBone = Bone.SkelRightHand;

	public int AnimFlags = 49;

	public bool Consumable = true;

	public int Heal;

	public int Armor;

	public string Fx;

	public int FxMs;

	public string LabelKey;

	public bool Instrument;

	public string ScenarioProp;

	public bool Combat;

	public string Buff;

	public float BuffSeconds;

	public bool Ammo;

	public string Effect;

	public bool Puff;
}
