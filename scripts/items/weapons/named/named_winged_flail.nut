// Famed Winged Flail: the named version, rolled like every vanilla named weapon (randomizeValues: more damage, more
// durability, less weight, ...) on top of the plain Winged Flail's numbers, with a famed name and one of two looks.
// Written the vanilla way (own numbers and skills, no BaseItemScript), so it works with or without Modular Vanilla.
this.named_winged_flail <- this.inherit("scripts/items/weapons/named/named_weapon", {
	m = {},
	function create()
	{
		this.named_weapon.create();
		this.m.Variant = this.Math.rand(1, 3);	// 1 gilded, 2 crimson, 3 blackened
		this.updateVariant();
		this.m.ID = "weapon.named_winged_flail";
		this.m.NameList = ::WingedFlail.FamedNames;
		this.m.Description = "A winged flail of rare make, its haft and head finished by a master's hand. Kings have been buried with lesser things, and men have been buried by this one.";
		this.m.Categories = "Flail, One-Handed";
		this.m.SlotType = this.Const.ItemSlot.Mainhand;
		this.m.ItemType = this.Const.Items.ItemType.Named | this.Const.Items.ItemType.Weapon | this.Const.Items.ItemType.MeleeWeapon | this.Const.Items.ItemType.OneHanded;
		this.m.ItemProperty = this.Const.Items.Property.IgnoresShieldwall;
		this.m.IsDoubleGrippable = true;
		this.m.IsAgainstShields = true;
		this.m.AddGenericSkill = true;
		this.m.ShowQuiver = false;
		this.m.ShowArmamentIcon = true;
		this.m.Value = 3400;	// as the famed Three-Headed Flail
		this.m.ShieldDamage = 0;
		// The plain Winged Flail's numbers, before the famed roll
		this.m.Condition = 60.0;
		this.m.ConditionMax = 60.0;
		this.m.StaminaModifier = -10;
		this.m.RegularDamage = 30;
		this.m.RegularDamageMax = 75;
		this.m.ArmorDamageMult = 1.0;
		this.m.DirectDamageMult = 0.3;
		this.m.ChanceToHitHead = 10;
		if (::Hooks.hasMod("mod_reforged"))
			this.m.Reach = 4;
		this.randomizeValues();
	}

	// Called again after loading a save, so the look survives (named_weapon stores Variant)
	function updateVariant()
	{
		this.m.IconLarge = "weapons/melee/winged_flail_01_named_0" + this.m.Variant + ".png";
		this.m.Icon = "weapons/melee/winged_flail_01_named_0" + this.m.Variant + "_70x70.png";
		this.m.ArmamentIcon = "icon_named_winged_flail_0" + this.m.Variant;	// brushes/winged_flail.brush
	}

	function onEquip()
	{
		this.named_weapon.onEquip();
		this.addSkill(this.new("scripts/skills/actives/flail_skill"));
		this.addSkill(this.new("scripts/skills/actives/lash_skill"));
	}
});
