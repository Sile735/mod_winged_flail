// Winged Flail - preload / registration
// Adds the Winged Flail (scripts/items/weapons/winged_flail.nut) and its famed version
// (scripts/items/weapons/named/named_winged_flail.nut) to the world:
// - shops: weaponsmiths that sell the Three-Headed Flail, and the marketplace of towns with a fortified outpost or a
//   stone watchtower (the armories)
// - bandit leaders can carry it
// - the famed version joins the named weapon lists: champions, weaponsmiths' famed stock, location loot, rewards
// Needs only Modern Hooks; works with or without MSU, Modular Vanilla and Reforged.

::WingedFlail <- {
	ID = "mod_winged_flail",
	Name = "Winged Flail",
	Version = "0.1.0",

	Script = "weapons/winged_flail",
	NamedScript = "weapons/named/named_winged_flail",

	ArmoryRarity = 85,		// marketplace roll threshold for the armories (Three-Headed Flail at weaponsmiths: 80)
	BanditLeaderChance = 7,	// 1 in 7: as one more weapon in the bandit leader's one-handed list (6-7 weapons)

	// Names of the famed version: "<prefix> <name>", "<name> <suffix>", "<someone>'s <name>"
	FamedNames = [
		"Winged Flail",
		"Knell",
		"Death Knell",
		"Vespers",
		"Requiem",
		"Toll",
		"Wingbeat",
		"Raven",
		"Harbinger",
		"Carrion Bell",
		"Thresher",
		"Last Rites"
	]
};

::WingedFlail.HooksMod <- ::Hooks.register(::WingedFlail.ID, ::WingedFlail.Version, ::WingedFlail.Name);

// Load after MSU and Reforged when they are installed (ignored when they are not)
::WingedFlail.HooksMod.queue([">mod_msu", ">mod_reforged"], function() {

	// ------------------------------------------------------------ shops

	// Weaponsmiths: wherever a shop list offers the Three-Headed Flail, offer the Winged Flail with the same rarity and
	// price. The settlement's onUpdateShopList runs after the building and the attached locations built the list
	// (vanilla, Reforged or other mods), so this follows whatever list a shop ends up with.
	::WingedFlail.HooksMod.hook("scripts/entity/world/settlement", function(q) {
		q.onUpdateShopList = @(__original) function( _id, _list )
		{
			local ret = __original(_id, _list);
			foreach (e in _list)
			{
				if ("S" in e && e.S == "weapons/three_headed_flail")
				{
					_list.push({ R = e.R, P = e.P, S = ::WingedFlail.Script });
					break;
				}
			}
			return ret;
		}
	});

	// Armories: the military sites that stock a town's marketplace with arms and armor
	foreach (location in ["fortified_outpost_location", "stone_watchtower_location"])
	{
		::WingedFlail.HooksMod.hook("scripts/entity/world/attached_location/" + location, function(q) {
			q.onUpdateShopList = @(__original) function( _id, _list )
			{
				__original(_id, _list);
				if (_id == "building.marketplace")
					_list.push({ R = ::WingedFlail.ArmoryRarity, P = 1.0, S = ::WingedFlail.Script });
			}
		});
	}

	// ------------------------------------------------------------ bandit leaders

	// Vanilla and Reforged both pick the leader's weapon from a fixed list inside assignRandomEquipment (Reforged
	// replaces the function). Afterwards: if the leader rolled an ordinary one-handed weapon, it becomes a Winged Flail
	// as often as one more entry in that list would. A weapon equipped before (e.g. a champion's famed one) is kept.
	::WingedFlail.HooksMod.hook("scripts/entity/tactical/enemies/bandit_leader", function(q) {
		q.assignRandomEquipment = @(__original) function()
		{
			local hadWeapon = this.m.Items.getItemAtSlot(::Const.ItemSlot.Mainhand) != null;
			__original();
			if (hadWeapon)
				return;

			local weapon = this.m.Items.getItemAtSlot(::Const.ItemSlot.Mainhand);
			if (weapon == null || !weapon.isItemType(::Const.Items.ItemType.OneHanded) || weapon.isItemType(::Const.Items.ItemType.Named))
				return;
			if (::Math.rand(1, ::WingedFlail.BanditLeaderChance) != 1)
				return;

			this.m.Items.unequip(weapon);
			this.m.Items.equip(::new("scripts/items/" + ::WingedFlail.Script));
		}
	});

	// ------------------------------------------------------------ famed version

	// Named weapon lists used by vanilla: champions (NamedMeleeWeapons), weaponsmiths' famed stock (NamedMeleeWeapons),
	// location loot and rewards (NamedWeapons). Reforged adds its own entries to the same lists.
	::Const.Items.NamedMeleeWeapons.push(::WingedFlail.NamedScript);
	::Const.Items.NamedWeapons.push(::WingedFlail.NamedScript);
});

// Reforged rolls champion weapons (bandit leaders among them) from its own item tables, which are built in the
// AfterHooks bucket. Add the famed Winged Flail there too, with the weight of every other entry.
::WingedFlail.HooksMod.queue([">mod_reforged"], function() {
	if (!("Reforged" in ::getroottable()) || !("ItemTable" in ::Reforged) || !("NamedNorthernWeaponMelee" in ::Reforged.ItemTable))
		return;
	::Reforged.ItemTable.NamedNorthernWeaponMelee.add("scripts/items/" + ::WingedFlail.NamedScript, 1);
}, ::Hooks.QueueBucket.AfterHooks);
