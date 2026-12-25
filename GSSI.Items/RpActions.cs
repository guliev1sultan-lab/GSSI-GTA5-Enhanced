using System.Collections.Generic;
using GTA;
using GTA.Math;

namespace GSSI.Items;

public static class RpActions
{
	private static readonly Vector3 HandFood = new Vector3(0.13f, 0.05f, 0.02f);

	private static readonly Vector3 HandFoodRot = new Vector3(-50f, 16f, 60f);

	private static readonly Vector3 HandCan = new Vector3(0.12f, 0.008f, 0.03f);

	private static readonly Vector3 HandCanRot = new Vector3(240f, -60f, 0f);

	private static readonly Dictionary<string, RpAction> actions = new Dictionary<string, RpAction>
	{
		["smoke"] = Smoke("WORLD_HUMAN_SMOKING"),
		["smoke_pot"] = new RpAction
		{
			Scenario = "WORLD_HUMAN_SMOKING_POT",
			Duration = 25f,
			Fx = "DrugsDrivingIn",
			FxMs = 20000,
			Effect = "weed",
			Puff = true,
			LabelKey = "use.smoke"
		},
		["coffee"] = new RpAction
		{
			Scenario = "WORLD_HUMAN_AA_COFFEE",
			Duration = 20f,
			Heal = 5,
			LabelKey = "use.drink"
		},
		["drink"] = new RpAction
		{
			Scenario = "WORLD_HUMAN_DRINKING",
			Duration = 20f,
			Heal = 5,
			LabelKey = "use.drink"
		},
		["soda"] = new RpAction
		{
			AnimDict = "mp_player_intdrink",
			Anim = "loop_bottle",
			Duration = 5f,
			Prop = "prop_ecola_can",
			PropPos = HandCan,
			PropRot = HandCanRot,
			Heal = 5,
			LabelKey = "use.drink"
		},
		["eat"] = new RpAction
		{
			AnimDict = "mp_player_inteat@burger",
			Anim = "mp_player_int_eat_burger",
			Duration = 5f,
			Prop = "prop_cs_burger_01",
			PropPos = HandFood,
			PropRot = HandFoodRot,
			Heal = 20,
			LabelKey = "use.eat"
		},
		["edible"] = new RpAction
		{
			AnimDict = "mp_player_inteat@burger",
			Anim = "mp_player_int_eat_burger",
			Duration = 5f,
			Fx = "DrugsMichaelAliensFightIn",
			FxMs = 30000,
			Effect = "edible",
			LabelKey = "use.eat"
		},
		["shroom"] = new RpAction
		{
			AnimDict = "mp_player_inteat@burger",
			Anim = "mp_player_int_eat_burger",
			Duration = 4f,
			Fx = "DrugsTrevorClownsFightIn",
			FxMs = 40000,
			Effect = "shroom",
			LabelKey = "use.eat"
		},
		["bandage"] = new RpAction
		{
			AnimDict = "amb@medic@standing@tendtodead@idle_a",
			Anim = "idle_a",
			Duration = 4f,
			Heal = 25,
			LabelKey = "use.heal"
		},
		["medkit"] = new RpAction
		{
			AnimDict = "amb@medic@standing@tendtodead@idle_a",
			Anim = "idle_a",
			Duration = 6f,
			Heal = 100,
			LabelKey = "use.heal"
		},
		["plate"] = new RpAction
		{
			Combat = true,
			Armor = 25,
			LabelKey = "use.plate"
		},
		["ammo"] = new RpAction
		{
			Combat = true,
			Ammo = true,
			LabelKey = "use.reload"
		},
		["painkiller"] = new RpAction
		{
			Combat = true,
			Heal = 15,
			Buff = "guard",
			BuffSeconds = 60f,
			LabelKey = "use.take"
		},
		["energy"] = new RpAction
		{
			Combat = true,
			Heal = 5,
			Buff = "speed",
			BuffSeconds = 60f,
			LabelKey = "use.drink"
		},
		["pill"] = new RpAction
		{
			AnimDict = "mp_suicide",
			Anim = "pill",
			Duration = 3f,
			Heal = 15,
			LabelKey = "use.take"
		},
		["coke"] = new RpAction
		{
			AnimDict = "anim@mp_player_intcelebrationmale@face_palm",
			Anim = "face_palm",
			Duration = 2.5f,
			Armor = 25,
			Fx = "DrugsTrevorClownsFightIn",
			FxMs = 25000,
			Effect = "coke",
			LabelKey = "use.take"
		},
		["meth"] = new RpAction
		{
			AnimDict = "mp_suicide",
			Anim = "pill",
			Duration = 3f,
			Fx = "DrugsMichaelAliensFightIn",
			FxMs = 30000,
			Effect = "meth",
			LabelKey = "use.take"
		},
		["ecstasy"] = new RpAction
		{
			AnimDict = "mp_suicide",
			Anim = "pill",
			Duration = 3f,
			Fx = "DrugsDrivingIn",
			FxMs = 30000,
			Effect = "ecstasy",
			LabelKey = "use.take"
		},
		["gas"] = new RpAction
		{
			AnimDict = "mp_player_intdrink",
			Anim = "loop_bottle",
			Duration = 4f,
			Prop = "prop_ld_flow_bottle",
			PropPos = HandCan,
			PropRot = HandCanRot,
			Fx = "DrugsDrivingIn",
			FxMs = 35000,
			Effect = "gas",
			LabelKey = "use.take"
		},
		["detector"] = new RpAction
		{
			Consumable = false,
			LabelKey = "use.work"
		},
		["music"] = Scen("WORLD_HUMAN_MUSICIAN", 0f, consumable: false, "use.play"),
		["guitar"] = new RpAction
		{
			Scenario = "WORLD_HUMAN_MUSICIAN",
			ScenarioProp = "prop_acc_guitar_01,prop_el_guitar_01,prop_el_guitar_02,prop_el_guitar_03",
			AnimDict = "amb@world_human_musician@guitar@male@idle_a",
			Anim = "idle_b",
			Duration = 0f,
			Prop = "prop_acc_guitar_01",
			PropBone = Bone.SkelSpine3,
			PropPos = new Vector3(-0.1f, 0.31f, 0.1f),
			PropRot = new Vector3(0f, 20f, 150f),
			AnimFlags = 49,
			Consumable = false,
			Instrument = true,
			LabelKey = "use.play"
		},
		["camera"] = Scen("WORLD_HUMAN_PAPARAZZI", 0f, consumable: false, "use.photo"),
		["binoculars"] = Scen("WORLD_HUMAN_BINOCULARS", 0f, consumable: false, "use.look"),
		["map"] = Scen("WORLD_HUMAN_TOURIST_MAP", 0f, consumable: false, "use.read"),
		["clipboard"] = Scen("WORLD_HUMAN_CLIPBOARD", 0f, consumable: false, "use.read"),
		["phone"] = Scen("WORLD_HUMAN_STAND_MOBILE", 0f, consumable: false, "use.call"),
		["selfie"] = Scen("WORLD_HUMAN_TOURIST_MOBILE", 0f, consumable: false, "use.photo"),
		["fishing"] = Scen("WORLD_HUMAN_STAND_FISHING", 0f, consumable: false, "use.fish"),
		["yoga"] = Scen("WORLD_HUMAN_YOGA", 0f, consumable: false, "use.train"),
		["weights"] = Scen("WORLD_HUMAN_MUSCLE_FREE_WEIGHTS", 0f, consumable: false, "use.train"),
		["hammer"] = Scen("WORLD_HUMAN_HAMMERING", 0f, consumable: false, "use.work"),
		["drill"] = Scen("WORLD_HUMAN_CONST_DRILL", 0f, consumable: false, "use.work"),
		["broom"] = Scen("WORLD_HUMAN_JANITOR", 0f, consumable: false, "use.work"),
		["leafblower"] = Scen("WORLD_HUMAN_GARDENER_LEAF_BLOWER", 0f, consumable: false, "use.work"),
		["torch"] = Scen("WORLD_HUMAN_SECURITY_SHINE_TORCH", 0f, consumable: false, "use.shine"),
		["golf"] = Scen("WORLD_HUMAN_GOLF_PLAYER", 0f, consumable: false, "use.play"),
		["tennis"] = Scen("WORLD_HUMAN_TENNIS_PLAYER", 0f, consumable: false, "use.play"),
		["welding"] = Scen("WORLD_HUMAN_WELDING", 0f, consumable: false, "use.work"),
		["party"] = Scen("WORLD_HUMAN_PARTYING", 0f, consumable: false, "use.dance"),
		["feast"] = new RpAction
		{
			AnimDict = "mp_player_inteat@burger",
			Anim = "mp_player_int_eat_burger",
			Duration = 8f,
			Prop = "prop_cs_burger_01",
			PropPos = HandFood,
			PropRot = HandFoodRot,
			Heal = 60,
			LabelKey = "use.eat"
		},
		["snack"] = new RpAction
		{
			AnimDict = "mp_player_inteat@burger",
			Anim = "mp_player_int_eat_burger",
			Duration = 3f,
			Prop = "prop_choc_ego",
			PropPos = HandFood,
			PropRot = HandFoodRot,
			Heal = 8,
			LabelKey = "use.eat"
		},
		["booze"] = new RpAction
		{
			Scenario = "WORLD_HUMAN_DRINKING",
			Duration = 20f,
			Heal = 10,
			Fx = "DrugsDrivingIn",
			FxMs = 25000,
			Effect = "booze",
			LabelKey = "use.drink"
		},
		["stupor"] = new RpAction
		{
			Scenario = "WORLD_HUMAN_STUPOR",
			Duration = 25f,
			Heal = 5,
			Fx = "DrugsDrivingIn",
			FxMs = 30000,
			Effect = "stupor",
			LabelKey = "use.drink"
		},
		["aa_smoke"] = Smoke("WORLD_HUMAN_AA_SMOKE"),
		["cheer"] = Scen("WORLD_HUMAN_CHEERING", 0f, consumable: false, "use.cheer"),
		["garden"] = Scen("WORLD_HUMAN_GARDENER_PLANT", 0f, consumable: false, "use.work"),
		["clean"] = Scen("WORLD_HUMAN_MAID_CLEAN", 0f, consumable: false, "use.work"),
		["wash"] = Scen("WORLD_HUMAN_BUM_WASH", 0f, consumable: false, "use.wash"),
		["mechanic"] = Scen("WORLD_HUMAN_VEHICLE_MECHANIC", 0f, consumable: false, "use.work"),
		["pushups"] = Scen("WORLD_HUMAN_PUSH_UPS", 0f, consumable: false, "use.train"),
		["situps"] = Scen("WORLD_HUMAN_SIT_UPS", 0f, consumable: false, "use.train"),
		["jog"] = Scen("WORLD_HUMAN_JOG_STANDING", 0f, consumable: false, "use.train"),
		["flex"] = Scen("WORLD_HUMAN_MUSCLE_FLEX", 0f, consumable: false, "use.train"),
		["sunbathe"] = Scen("WORLD_HUMAN_SUNBATHE", 0f, consumable: false, "use.rest"),
		["sunbathe_back"] = Scen("WORLD_HUMAN_SUNBATHE_BACK", 0f, consumable: false, "use.rest"),
		["picnic"] = Scen("WORLD_HUMAN_PICNIC", 0f, consumable: false, "use.rest"),
		["slumped"] = Scen("WORLD_HUMAN_BUM_SLUMPED", 0f, consumable: false, "use.rest"),
		["fire"] = Scen("WORLD_HUMAN_STAND_FIRE", 0f, consumable: false, "use.warm"),
		["statue"] = Scen("WORLD_HUMAN_HUMAN_STATUE", 0f, consumable: false, "use.pose"),
		["superhero"] = Scen("WORLD_HUMAN_SUPERHERO", 0f, consumable: false, "use.pose"),
		["parking"] = Scen("WORLD_HUMAN_CAR_PARK_ATTENDANT", 0f, consumable: false, "use.work"),
		["guard"] = Scen("WORLD_HUMAN_GUARD_STAND", 0f, consumable: false, "use.guard"),
		["cop"] = Scen("WORLD_HUMAN_COP_IDLES", 0f, consumable: false, "use.guard"),
		["window_shop"] = Scen("WORLD_HUMAN_WINDOW_SHOP_BROWSE", 0f, consumable: false, "use.read"),
		["lean"] = Scen("WORLD_HUMAN_LEANING", 0f, consumable: false, "use.rest"),
		["film"] = Scen("WORLD_HUMAN_MOBILE_FILM_SHOCKING", 0f, consumable: false, "use.photo"),
		["text"] = Scen("WORLD_HUMAN_STAND_MOBILE_UPRIGHT", 0f, consumable: false, "use.call"),
		["hiker"] = Scen("WORLD_HUMAN_HIKER_STANDING", 0f, consumable: false, "use.look"),
		["deal"] = Scen("WORLD_HUMAN_DRUG_DEALER", 0f, consumable: false, "use.deal"),
		["deal_hard"] = Scen("WORLD_HUMAN_DRUG_DEALER_HARD", 0f, consumable: false, "use.deal"),
		["impatient"] = Scen("WORLD_HUMAN_STAND_IMPATIENT", 0f, consumable: false, "use.wait"),
		["power_walk"] = Scen("WORLD_HUMAN_POWER_WALKER", 0f, consumable: false, "use.train")
	};

	private static RpAction Smoke(string scenario)
	{
		RpAction rpAction = Scen(scenario, 25f, consumable: true, "use.smoke");
		rpAction.Puff = true;
		return rpAction;
	}

	private static RpAction Scen(string scenario, float duration, bool consumable, string label)
	{
		return new RpAction
		{
			Scenario = scenario,
			Duration = duration,
			Consumable = consumable,
			LabelKey = label
		};
	}

	public static bool Has(string key)
	{
		if (key != null)
		{
			return actions.ContainsKey(key);
		}
		return false;
	}

	public static RpAction Get(string key)
	{
		if (!Has(key))
		{
			return null;
		}
		return actions[key];
	}
}
