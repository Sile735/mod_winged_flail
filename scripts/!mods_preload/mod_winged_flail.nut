// Winged Flail - preload / registration
// Adds the Winged Flail (scripts/items/weapons/winged_flail.nut) and its famed version
// (scripts/items/weapons/named/named_winged_flail.nut) to the world:
// - shops: northern weaponsmiths that sell the Three-Headed Flail; no marketplaces, no southern shops
// - bandits and undead that can carry a Winged Mace can carry it
// - the famed version joins the named weapon lists: champions, weaponsmiths' famed stock, location loot, rewards
//   (not southern shops or gladiators: it is a northern weapon)
// Needs only Modern Hooks; works with or without MSU, Modular Vanilla and Reforged.

::WingedFlail <- {
	ID = "mod_winged_flail",
	Name = "Winged Flail",
	Version = "0.1.2",

	Script = "weapons/winged_flail",
	NamedScript = "weapons/named/named_winged_flail",

	// Bandits and undead that can carry a Winged Mace also carry the Winged Flail, as one more entry in the one-handed
	// weapon list the Winged Mace is in: 1 in (size of that list + 1). Reforged replaces these lists and adds the
	// Robber Baron and the Fallen Hero; its zombie knight no longer carries a Winged Mace.
	CarriersReforged = {
		"scripts/entity/tactical/enemies/bandit_leader": 7,		// 6 one-handed weapons
		"scripts/entity/tactical/enemies/rf_bandit_baron": 7,	// Robber Baron, 6 one-handed weapons
		"scripts/entity/tactical/enemies/rf_zombie_hero": 7		// Fallen Hero, 6 one-handed weapons
	},
	CarriersVanilla = {
		"scripts/entity/tactical/enemies/bandit_leader": 8,		// 7 one-handed weapons
		"scripts/entity/tactical/enemies/zombie_knight": 8		// Fallen Hero, 7 one-handed weapons
	},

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

// Takes the famed Winged Flail out of the famed weapon lists for a moment (for southern sources that draw from them).
// Returns where it was, for restoreFamed.
::WingedFlail.hideFamed <- function()
{
	local hidden = [];
	foreach (list in [::Const.Items.NamedMeleeWeapons, ::Const.Items.NamedWeapons])
	{
		local i = list.find(::WingedFlail.NamedScript);
		if (i != null)
		{
			list.remove(i);
			hidden.push([list, i]);
		}
	}
	return hidden;
}

// Puts the famed Winged Flail back where hideFamed took it from
::WingedFlail.restoreFamed <- function( _hidden )
{
	foreach (h in _hidden)
		h[0].insert(h[1], ::WingedFlail.NamedScript);
}

::WingedFlail.HooksMod <- ::Hooks.register(::WingedFlail.ID, ::WingedFlail.Version, ::WingedFlail.Name);

// Load after MSU and Reforged when they are installed (ignored when they are not)
::WingedFlail.HooksMod.queue([">mod_msu", ">mod_reforged"], function() {

	// ------------------------------------------------------------ shops

	// The Winged Flail is a northern weapon. Northern weaponsmiths that offer the Three-Headed Flail offer the Winged
	// Flail too, with the same rarity and price. Southern shops never stock it, plain or famed (the southern weaponsmith
	// otherwise draws its famed stock from the same list as the northern one).
	// The settlement's onUpdateShopList runs after the building and the attached locations built the list (vanilla,
	// Reforged or other mods), so this sees whatever list a shop ends up with.
	::WingedFlail.HooksMod.hook("scripts/entity/world/settlement", function(q) {
		q.onUpdateShopList = @(__original) function( _id, _list )
		{
			local ret = __original(_id, _list);
			if (this.isSouthern())
			{
				for (local i = _list.len() - 1; i >= 0; i--)
				{
					local e = _list[i];
					if ("S" in e && (e.S == ::WingedFlail.Script || e.S == ::WingedFlail.NamedScript))
						_list.remove(i);
				}
				return ret;
			}
			if (_id != "building.weaponsmith")
				return ret;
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

	// ------------------------------------------------------------ bandits and undead

	// Each carrier picks its weapon from a fixed list inside assignRandomEquipment (Reforged replaces those functions).
	// Afterwards: if it rolled an ordinary one-handed weapon, that becomes a Winged Flail as often as one more entry in
	// the list would. A weapon equipped before (e.g. a champion's famed one) is kept.
	local carriers = ::Hooks.hasMod("mod_reforged") ? ::WingedFlail.CarriersReforged : ::WingedFlail.CarriersVanilla;
	foreach (script, chance in carriers)
	{
		local oneIn = chance;	// a local per loop pass, so each hook keeps its own value
		::WingedFlail.HooksMod.hook(script, function(q) {
			q.assignRandomEquipment = @(__original) function()
			{
				local hadWeapon = this.m.Items.getItemAtSlot(::Const.ItemSlot.Mainhand) != null;
				__original();
				if (hadWeapon)
					return;

				local weapon = this.m.Items.getItemAtSlot(::Const.ItemSlot.Mainhand);
				if (weapon == null || !weapon.isItemType(::Const.Items.ItemType.OneHanded) || weapon.isItemType(::Const.Items.ItemType.Named))
					return;
				if (::Math.rand(1, oneIn) != 1)
					return;

				this.m.Items.unequip(weapon);
				this.m.Items.equip(::new("scripts/items/" + ::WingedFlail.Script));
			}
		});
	}

	// Gladiators are southern fighters: when a champion gladiator rolls a famed weapon from the northern list, the
	// famed Winged Flail is left out of it.
	::WingedFlail.HooksMod.hook("scripts/entity/tactical/humans/gladiator", function(q) {
		q.makeMiniboss = @(__original) function()
		{
			local hidden = ::WingedFlail.hideFamed();
			try
			{
				local ret = __original();
				::WingedFlail.restoreFamed(hidden);
				return ret;
			}
			catch (e)
			{
				::WingedFlail.restoreFamed(hidden);	// never leave the famed weapon lists changed
				throw e;
			}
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
