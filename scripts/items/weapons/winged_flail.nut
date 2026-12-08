// Winged Flail: a one-handed war flail with a single winged head.
// Numbers are those of the vanilla Three-Headed Flail (damage, armor, condition, weight, value), but it strikes once
// like the plain Flail: it carries the Flail and Lash skills instead of Cascade and Hail.
// It does not copy the Three-Headed Flail's extra durability loss on hits; it wears like any other weapon.
this.winged_flail <- this.inherit("scripts/items/weapons/weapon", {
	m = {},
	function create()
	{
		this.weapon.create();
		this.m.ID = "weapon.winged_flail";
		this.m.Name = "Winged Flail";
		this.m.Description = "A haft of blackened steel bound in brass, with a single winged head on a heavy chain. Forged for war rather than threshing, it swings over or around shield cover and lands like a falling bell.";
		this.m.Categories = "Flail, One-Handed";	// MSU builds the weapon type from this when it is installed
		this.m.IconLarge = "weapons/melee/winged_flail_01.png";
		this.m.Icon = "weapons/melee/winged_flail_01_70x70.png";
		this.m.SlotType = this.Const.ItemSlot.Mainhand;
		this.m.ItemType = this.Const.Items.ItemType.Weapon | this.Const.Items.ItemType.MeleeWeapon | this.Const.Items.ItemType.OneHanded;
		this.m.ItemProperty = this.Const.Items.Property.IgnoresShieldwall;
		this.m.IsDoubleGrippable = true;
		this.m.IsAgainstShields = true;
		this.m.AddGenericSkill = true;
		this.m.ShowQuiver = false;
		this.m.ShowArmamentIcon = true;
		this.m.ArmamentIcon = "icon_winged_flail_01";	// in-hand sprite, brushes/winged_flail.brush (also "_bloodied"); same size and placement as the Flail
		this.m.Value = 1500;
		this.m.ShieldDamage = 0;
		this.m.Condition = 60.0;
		this.m.ConditionMax = 60.0;
		this.m.StaminaModifier = -10;
		this.m.RegularDamage = 30;
		this.m.RegularDamageMax = 75;
		this.m.ArmorDamageMult = 1.0;
		this.m.DirectDamageMult = 0.3;
		this.m.ChanceToHitHead = 10;
		// Reforged gives every weapon a Reach value (one-handed flails: 4). Without Reforged the field does not exist.
		// (Checked by mod, not with `in`: the field sits in the parent's m table, which `in` may not look through.)
		if (::Hooks.hasMod("mod_reforged"))
			this.m.Reach = 4;
	}

	function onEquip()
	{
		this.weapon.onEquip();
		this.addSkill(this.new("scripts/skills/actives/flail_skill"));
		this.addSkill(this.new("scripts/skills/actives/lash_skill"));
	}
});
