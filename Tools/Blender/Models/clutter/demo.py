"""Demo: every clutter piece on a plain floor. Large workshop pieces stand at the back, the ground props (tools,
sacks, crates) in the middle, and the table-top items in rows at the front, one sheet after another.
Positions are (u, v) = (screen right, screen up) for the demo camera, which looks in from +X / -Y."""
WORLD = 0.9
SUN = 2.6
GROUND_Z = 0.0
GROUND = (0.2, 0.18, 0.16, 1)
LIGHTS = [(1.0, -1.0, 2.5, 400, (1.0, 0.9, 0.75))]
K = 0.7071
P = lambda u, v: ((u - v) * K, (u + v) * K)
SHOTS = [("level", 13.5, P(0.0, 0.4) + (0.3,)), ("large", 7.0, P(0.0, 3.6) + (0.5,)), ("ground", 5.0, P(0.0, 0.9) + (0.2,)),
         ("table", 3.4, P(-1.6, -1.9) + (0.05,)), ("table2", 3.4, P(1.6, -1.9) + (0.05,)), ("coins", 1.0, P(-2.4, -2.5) + (0.02,))]

LARGE = ["forge_hearth", "bellows", "anvil_on_stump", "grindstone", "quench_trough", "work_bench_vise",
         "work_table", "shelf_unit", "writing_desk", "stool", "basin_stone", "drying_rack"]
GROUNDP = "hammer saw shovel pickaxe pitchfork hoe axe_felling mallet chisel plane_wood sack_tied sack_slumped basket_open basket_lidded barrel bucket jar_clay_tall waterskin backpack crate_small crate_large crate_open chest_wood strongbox_iron rope_coil hay_bale bedroll".split()
SMALL = ("plate_wood plate_pewter bowl_clay bowl_wood mug_pewter jug_clay goblet_pewter spoon_wood spoon_pewter knife_table fork_pewter loaf_round cheese_wheel cheese_wedge apples_three fish_on_board joint_on_plate cabbage carrots_bunch sausages_string fowl_on_plate pot_iron pan_iron cauldron_small ladle_iron kettle_copper pot_clay_lidded "
         "book_clasped book_plain book_small book_stack book_open slate_tablet letter_sealed inkpot_quill scroll_roll scroll_tied scrolls_bundle parchment_sheet scroll_case satchel candle_dish_clay candlestick_iron candlestick_brass candelabra_iron oil_lamp_clay lantern_iron torch_unlit chamberstick_pewter "
         "coin_gold coin_silver coin_copper coin_stack_gold coin_pile_mixed coin_heap_copper pouch_cloth purse_open coin_box "
         "potion_round_red potion_tall_amber potion_stout_green potion_round_amber potion_pear_yellow potion_stout_dark potion_cone_yellow potion_vial_empty potion_round_red_large "
         "bottle_wine_green bottle_clear jug_stoneware jar_clay_lidded pot_glazed jar_glass_corked bottle_wicker tankard_wood flask_stoneware "
         "alembic flask_on_stand mortar_pestle balance_scale tripod_pot funnel_glass crucible_tongs brazier_iron retort_glass herb_bundle herbs_hanging jar_powder mushroom_box jar_herbs_glass sack_seeds bowl_powder roots_on_cloth dish_bone_feather "
         "tongs_smith hammer_smith sledge punches_three file_rasp ingot_stack bar_stock horseshoe coal_heap hinge_strap spikes_bundle padlock_key hook_s chain_length hook_wall horseshoes_pair blade_blank handles_pair").split()
HANG = {"herbs_hanging": 0.3, "drying_rack": 1.3}


def layout(put):
    for i, n in enumerate(LARGE):
        put(n, *P(-4.5 + 1.8 * (i % 6), 4.6 - 2.0 * (i // 6)), HANG.get(n, 0.0), rot=45)
    for i, n in enumerate(GROUNDP):
        put(n, *P(-3.6 + 0.9 * (i % 9), 1.7 - 0.85 * (i // 9)), 0.0, rot=45)
    for i, n in enumerate(SMALL):
        put(n, *P(-3.12 + 0.39 * (i % 17), -0.9 - 0.42 * (i // 17)), HANG.get(n, 0.0), rot=45)
