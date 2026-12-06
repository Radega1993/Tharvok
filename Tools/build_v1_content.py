#!/usr/bin/env python3
"""Writes the V1 catalogs under Assets/Umbral/Resources/Umbral/Data."""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1] / "Assets" / "Umbral" / "Resources" / "Umbral" / "Data"

RACES = [
    ("dwarf", "Enano", 8, 14, 2, 3, 1, 5, 0, 1, 1.25, 2.6, "defender_t1", "defender_character"),
    ("elf", "Elfo", 5, 10, 1, 2, 6, 12, 1, 2, 1.00, 3.4, "archer_t1", "archer_character"),
    ("groshak", "Groshak", 9, 15, 2, 3, 3, 8, 1, 2, 1.45, 2.7, "groshak_t1", "groshak_character"),
    ("korax", "Korax", 6, 11, 1, 2, 4, 9, 1, 2, 0.95, 3.5, "korax_t1", "korax_character"),
    ("lincer", "Lincer", 6, 11, 1, 2, 5, 10, 1, 2, 0.90, 3.1, "lincer_t1", "lincer_character"),
    ("goblin", "Goblin", 3, 8, 1, 1, 7, 13, 2, 3, 1.15, 3.0, "alchemist_t1", "alchemist_character"),
    ("draxxis", "Draxxis", 4, 9, 1, 2, 7, 13, 2, 3, 1.30, 3.2, "bard_t1", "bard_character"),
    ("human", "Humano", 5, 11, 1, 2, 5, 11, 1, 2, 1.10, 3.0, "cleric_t1", "cleric_character"),
    ("orc", "Orco", 10, 16, 2, 3, 1, 5, 0, 1, 1.20, 2.5, "orc_t1", "orc_character"),
    ("gnoll", "Gnoll", 7, 13, 1, 2, 2, 7, 1, 1, 0.85, 2.8, "gnoll_t1", "gnoll_character"),
]

# id, name, attack, damage, cdr, range, aura, aura_range, air, air_bonus, attacks, ability
def A(**k):
    base = {
        "every": 0, "direct": 1, "splash": 0, "splashCount": 0, "splashRadius": 0,
        "splashIfAir": False, "slow": 0, "slowSeconds": 0, "slowExtra": 0, "slowRadius": 0,
        "rootSeconds": 0, "rootExtra": 0, "rootRadius": 0,
        "vulnerable": 0, "vulnerableSeconds": 0, "vulnerableExtra": 0, "vulnerableRadius": 0,
        "dot": 0, "dotSeconds": 0, "dotExtra": 0, "dotRadius": 0,
        "shred": 0, "shredKind": "", "shredSeconds": 0, "shredExtra": 0, "shredRadius": 0,
        "magicFromStat": 0, "magicExtra": 0, "magicRadius": 0,
        "executeBelow": 0, "crit": 0, "onKill": 0, "onKillCount": 0, "onKillRadius": 0,
        "followUpAttacks": 0, "followUpDamage": 0,
        "pulseSeconds": 0, "pulseHaste": 0, "pulseSlow": 0, "pulseSlowCount": 0,
    }
    base.update(k)
    return base

CLASSES = [
    ("assassin", "Asesino", 1, "", "physical", 0, 0.12, 0, 0, 0, False, 0, True, A(every=4, direct=1.75)),
    ("berserker", "Berserker", 1, "", "physical", 0.12, 0, 0, 0, 0, False, 0, True, A(every=3, splash=0.45, splashCount=2, splashRadius=1.1)),
    ("warlock", "Brujo", 1, "", "magic", 0.10, 0, 0, 0, 0, False, 0, True, A(every=3, vulnerable=0.12, vulnerableSeconds=3)),
    ("knight", "Caballero", 1, "", "physical", 0, 0, 0.5, 0, 0, False, 0, True, A(every=3, slow=0.25, slowSeconds=1.5)),
    ("sentinel", "Centinela", 1, "", "physical", 0, 0, 0.8, 0, 0, True, 0.25, True, A()),
    ("shaman", "Chamán", 1, "", "magic", 0, 0.08, 0, 0, 0, False, 0, True, A(every=3, splash=0.55, splashCount=2, splashRadius=1.8)),
    ("cleric", "Clérigo", 1, "", "support", 0, 0, 0, 0.12, 0, False, 0, False, A(pulseSeconds=6, pulseHaste=0.10)),
    ("druid", "Druida", 1, "", "magic", 0, 0, 0.5, 0, 0, False, 0, True, A(every=4, rootSeconds=0.7, slow=0.25, slowSeconds=2, slowExtra=2, slowRadius=1.5)),
    ("mage", "Mago", 1, "", "magic", 0.15, 0, 0, 0, 0, False, 0, True, A(every=4, splash=0.60, splashCount=3, splashRadius=1.4)),
    ("paladin", "Paladín", 1, "", "physical", 0.08, 0, 0, 0, 0, False, 0, True, A(every=3, magicFromStat=0.45)),
    ("templar", "Templario", 1, "", "physical", 0.10, 0, 0, 0, 0, False, 0, True, A(every=3, shred=0.15, shredKind="physical", shredSeconds=3)),
    ("necromancer", "Nigromante", 1, "", "mixed", 0.08, 0, 0, 0, 0, False, 0, True, A(every=3, dot=0.45, dotSeconds=3)),
    ("assassin_shadow", "Hoja de las Sombras", 2, "assassin", "physical", 0, 0.20, 0, 0, 0, False, 0, True, A(every=3, crit=2)),
    ("assassin_executioner", "Verdugo del Umbral", 2, "assassin", "physical", 0.22, 0, 0, 0, 0, False, 0, True, A(every=4, direct=1.5, executeBelow=0.20)),
    ("berserker_ravager", "Devastador", 2, "berserker", "physical", 0.22, 0, 0, 0, 0, False, 0, True, A(every=3, splash=0.75, splashCount=4, splashRadius=1.4)),
    ("berserker_frenzy", "Heraldo de la Furia", 2, "berserker", "physical", 0, 0.18, 0, 0, 0, False, 0, True, A(every=3, direct=1.7, followUpAttacks=2, followUpDamage=0.20)),
    ("warlock_hex", "Tejedor de Maldiciones", 2, "warlock", "magic", 0, 0, 0.7, 0, 0, False, 0, True, A(every=2, vulnerable=0.20, vulnerableSeconds=4, vulnerableExtra=2, vulnerableRadius=1.5)),
    ("warlock_abyss", "Invocador del Abismo", 2, "warlock", "magic", 0.22, 0, 0, 0, 0, False, 0, True, A(every=3, dot=0.55, dotSeconds=4)),
    ("knight_bastion", "Guardián del Bastión", 2, "knight", "physical", 0, 0, 1.0, 0, 0, False, 0, True, A(every=3, slow=0.40, slowSeconds=2.5, slowExtra=2, slowRadius=1.3)),
    ("knight_vanguard", "Lanza de la Vanguardia", 2, "knight", "physical", 0.20, 0, 0, 0, 0, False, 0, True, A(every=3, direct=1.5, splash=0.50, splashCount=2, splashRadius=1.5)),
    ("sentinel_sky", "Vigía Celeste", 2, "sentinel", "physical", 0, 0, 1.2, 0, 0, True, 0.50, True, A(every=3, splash=0.50, splashCount=2, splashRadius=1.8, splashIfAir=True)),
    ("sentinel_marksman", "Tirador de Lindes", 2, "sentinel", "physical", 0, 0, 1.0, 0, 0, True, 0, True, A(every=3, direct=1.8)),
    ("shaman_storm", "Portador de Tormentas", 2, "shaman", "magic", 0, 0.15, 0, 0, 0, False, 0, True, A(every=3, splash=0.75, splashCount=4, splashRadius=2.2)),
    ("shaman_totem", "Custodio Totémico", 2, "shaman", "magic", 0, 0, 0.8, 0, 0, False, 0, True, A(every=3, shred=0.20, shredKind="magic", shredSeconds=4, shredExtra=2, shredRadius=1.5)),
    ("cleric_luminary", "Luminaria del Alba", 2, "cleric", "support", 0, 0, 0, 0.20, 0.5, False, 0, False, A(pulseSeconds=5, pulseHaste=0.18)),
    ("cleric_battle", "Custodia de la Vigilia", 2, "cleric", "support", 0, 0, 0, 0.12, 0, False, 0, False, A(pulseSeconds=4, pulseSlow=0.35, pulseSlowCount=6)),
    ("druid_roots", "Guardián de las Raíces", 2, "druid", "magic", 0, 0, 0.9, 0, 0, False, 0, True, A(every=3, rootSeconds=0.8, rootExtra=2, rootRadius=1.5, slow=0.35, slowSeconds=2, slowExtra=2, slowRadius=1.5)),
    ("druid_thorns", "Espina del Bosque", 2, "druid", "magic", 0.18, 0, 0, 0, 0, False, 0, True, A(every=3, dot=0.35, dotSeconds=3, dotExtra=3, dotRadius=1.6)),
    ("mage_archmage", "Archimago Rúnico", 2, "mage", "magic", 0.28, 0, 0, 0, 0, False, 0, True, A(every=3, splash=0.80, splashCount=4, splashRadius=1.8)),
    ("mage_frost", "Tejedor de Escarcha", 2, "mage", "magic", 0, 0.15, 0, 0, 0, False, 0, True, A(every=3, splash=0.45, splashCount=3, splashRadius=1.6, slow=0.40, slowSeconds=2.5, slowExtra=3, slowRadius=1.6)),
    ("paladin_dawn", "Justiciero del Alba", 2, "paladin", "physical", 0.18, 0, 0, 0, 0, False, 0, True, A(every=3, magicFromStat=0.80)),
    ("paladin_oath", "Guardián del Juramento", 2, "paladin", "physical", 0, 0, 0.7, 0, 0, False, 0, True, A(every=3, magicFromStat=0.40, magicExtra=2, magicRadius=1.5, slow=0.25, slowSeconds=2, slowExtra=2, slowRadius=1.5)),
    ("templar_inquisitor", "Inquisidor del Sello", 2, "templar", "physical", 0.20, 0, 0, 0, 0, False, 0, True, A(every=2, shred=0.25, shredKind="physical", shredSeconds=4)),
    ("templar_crusader", "Cruzado de la Forja", 2, "templar", "physical", 0, 0.15, 0, 0, 0, False, 0, True, A(every=3, splash=0.50, splashCount=3, splashRadius=1.4, shred=0.18, shredKind="physical", shredSeconds=3, shredExtra=3, shredRadius=1.4)),
    ("necromancer_blight", "Señor de la Pestilencia", 2, "necromancer", "mixed", 0.18, 0, 0, 0, 0, False, 0, True, A(every=3, dot=0.50, dotSeconds=4, dotExtra=3, dotRadius=1.7)),
    ("necromancer_soul", "Segador de Almas", 2, "necromancer", "mixed", 0, 0.15, 0, 0, 0, False, 0, True, A(every=3, direct=1.65, onKill=0.60, onKillCount=2, onKillRadius=1.8)),
]

# id, name, slot, subtype, price, f, m, r, c
ITEMS = [
    ("I001", "Hoja de bronce", "weapon", "sword", 8, 4, 0, 0, 0),
    ("I002", "Foco rúnico", "weapon", "focus", 8, 0, 4, 0, 0),
    ("I003", "Amuleto del umbral", "accessory", "amulet", 12, 2, 2, 0, 0),
    ("I004", "Daga de hierro", "weapon", "dagger", 14, 3, 0, 0, 5),
    ("I005", "Espada de guardia", "weapon", "sword", 24, 8, 0, 0, 0),
    ("I006", "Cimitarra de las dunas", "weapon", "sword", 38, 10, 0, 0, 4),
    ("I007", "Estilete sombrío", "weapon", "dagger", 52, 9, 3, 0, 7),
    ("I008", "Mandoble templado", "weapon", "sword", 65, 18, 0, 0, 0),
    ("I009", "Espada de la Vigilia", "weapon", "sword", 90, 19, 4, 0.2, 0),
    ("I010", "Hoja del juramento", "weapon", "sword", 125, 24, 8, 0, 0),
    ("I011", "Colmillo del verdugo", "weapon", "dagger", 170, 30, 2, 0, 8),
    ("I012", "Espada de la cornisa", "weapon", "sword", 220, 42, 0, 0.3, 0),
    ("I013", "Maza de hierro", "weapon", "mace", 12, 5, 0, 0, 0),
    ("I014", "Hacha de cantería", "weapon", "axe", 20, 7, 0, 0.1, 0),
    ("I015", "Martillo enano", "weapon", "hammer", 35, 12, 0, 0, 0),
    ("I016", "Hacha de guerra", "weapon", "axe", 50, 15, 0, 0, 2),
    ("I017", "Maza de coral oscuro", "weapon", "mace", 68, 13, 7, 0, 0),
    ("I018", "Rompepiedras", "weapon", "hammer", 85, 22, 0, 0, 0),
    ("I019", "Hacha del jefe tribal", "weapon", "axe", 115, 25, 0, 0, 4),
    ("I020", "Martillo de runas", "weapon", "hammer", 145, 24, 12, 0, 0),
    ("I021", "Maza de los ancestros", "weapon", "mace", 185, 33, 8, 0, 2),
    ("I022", "Quebrantamontañas", "weapon", "hammer", 240, 45, 4, 0, 0),
    ("I023", "Arco de avellano", "weapon", "bow", 12, 3, 0, 0.3, 0),
    ("I024", "Honda de cuero", "weapon", "sling", 15, 3, 0, 0.1, 5),
    ("I025", "Arco de cazador", "weapon", "bow", 30, 7, 0, 0.5, 0),
    ("I026", "Ballesta ligera", "weapon", "crossbow", 42, 11, 0, 0.4, 0),
    ("I027", "Arco de hoja clara", "weapon", "bow", 58, 11, 3, 0.5, 3),
    ("I028", "Arco de las alturas", "weapon", "bow", 80, 15, 0, 0.8, 0),
    ("I029", "Ballesta de acero", "weapon", "crossbow", 110, 23, 0, 0.5, 0),
    ("I030", "Arco de luna velada", "weapon", "bow", 145, 17, 12, 0.7, 0),
    ("I031", "Ballesta de precisión", "weapon", "crossbow", 180, 28, 0, 0.8, 4),
    ("I032", "Arco del horizonte", "weapon", "bow", 235, 34, 4, 1.0, 3),
    ("I033", "Lanza de fresno", "weapon", "spear", 12, 4, 0, 0.2, 0),
    ("I034", "Pica del camino", "weapon", "pike", 22, 6, 0, 0.4, 0),
    ("I035", "Alabarda de milicia", "weapon", "halberd", 35, 10, 0, 0.3, 0),
    ("I036", "Tridente de ribera", "weapon", "trident", 48, 10, 4, 0.3, 0),
    ("I037", "Lanza de los estandartes", "weapon", "spear", 65, 14, 0, 0.5, 0),
    ("I038", "Guadaña de obsidiana", "weapon", "scythe", 88, 13, 10, 0.3, 0),
    ("I039", "Pica de la frontera", "weapon", "pike", 115, 24, 0, 0.5, 0),
    ("I040", "Alabarda de plata", "weapon", "halberd", 150, 24, 8, 0.6, 0),
    ("I041", "Lanza del centinela", "weapon", "spear", 190, 30, 0, 0.8, 4),
    ("I042", "Bidente del alba", "weapon", "trident", 230, 33, 11, 0.5, 0),
    ("I043", "Vara de sauce", "weapon", "staff", 12, 0, 5, 0.1, 0),
    ("I044", "Grimorio de iniciación", "weapon", "grimoire", 20, 0, 7, 0, 0),
    ("I045", "Bastón de ámbar", "weapon", "staff", 35, 0, 12, 0, 0),
    ("I046", "Libro de conjuros", "weapon", "grimoire", 48, 0, 13, 0, 4),
    ("I047", "Bastón de raíces", "weapon", "staff", 65, 3, 15, 0.4, 0),
    ("I048", "Grimorio del fanal", "weapon", "grimoire", 88, 0, 22, 0, 0),
    ("I049", "Cetro de tormentas", "weapon", "scepter", 115, 0, 23, 0.4, 4),
    ("I050", "Tomo del osario", "weapon", "grimoire", 145, 7, 28, 0, 0),
    ("I051", "Bastón de escarcha", "weapon", "staff", 185, 0, 34, 0.6, 0),
    ("I052", "Grimorio del archimago", "weapon", "grimoire", 240, 0, 45, 0.3, 0),
    ("I053", "Cristal de rocío", "weapon", "focus", 12, 0, 4, 0.2, 0),
    ("I054", "Orbe de cobre", "weapon", "orb", 22, 0, 6, 0, 4),
    ("I055", "Esfera de ceniza", "weapon", "orb", 35, 3, 8, 0.2, 0),
    ("I056", "Talismán de raíces", "weapon", "focus", 48, 0, 12, 0.4, 0),
    ("I057", "Relicario de vigilia", "weapon", "relic", 67, 7, 12, 0.3, 0),
    ("I058", "Orbe de aether", "weapon", "orb", 88, 0, 19, 0.5, 0),
    ("I059", "Foco de las corrientes", "weapon", "focus", 115, 0, 22, 0.7, 0),
    ("I060", "Relicario de dos mundos", "weapon", "relic", 150, 15, 18, 0, 0),
    ("I061", "Orbe de las estrellas", "weapon", "orb", 190, 0, 31, 0.5, 5),
    ("I062", "Corazón rúnico de basalto", "weapon", "focus", 235, 10, 37, 0.2, 0),
    ("I063", "Jubón de cuero", "armor", "armor", 8, 2, 0, 0, 0),
    ("I064", "Túnica de aprendiz", "armor", "robe", 8, 0, 2, 0, 0),
    ("I065", "Cota de malla", "armor", "armor", 20, 5, 0, 0, 0),
    ("I066", "Manto de explorador", "armor", "cloak", 25, 2, 1, 0.3, 0),
    ("I067", "Túnica ritual", "armor", "robe", 38, 0, 7, 0, 0),
    ("I068", "Coraza de vigilia", "armor", "armor", 50, 9, 0, 0, 0),
    ("I069", "Manto de rapidez", "armor", "cloak", 65, 2, 2, 0, 8),
    ("I070", "Vestidura del fanal", "armor", "robe", 85, 0, 11, 0.4, 0),
    ("I071", "Placas de basalto", "armor", "armor", 120, 15, 3, 0, 0),
    ("I072", "Manto del guardián", "armor", "cloak", 160, 8, 8, 0.6, 0),
    ("I073", "Broquel de madera", "armor", "shield", 8, 2, 0, 0.1, 0),
    ("I074", "Escudo de hierro", "armor", "shield", 18, 4, 0, 0.2, 0),
    ("I075", "Rodillera de combate", "armor", "shield", 25, 3, 0, 0, 5),
    ("I076", "Égida de cobre", "armor", "shield", 35, 4, 3, 0, 0),
    ("I077", "Escudo del bastión", "armor", "shield", 48, 8, 0, 0.2, 0),
    ("I078", "Égida de cristal", "armor", "shield", 65, 2, 9, 0, 0),
    ("I079", "Escudo de la forja", "armor", "shield", 85, 12, 0, 0.3, 0),
    ("I080", "Égida del juramento", "armor", "shield", 110, 10, 8, 0, 0),
    ("I081", "Guardia de runas", "armor", "shield", 145, 9, 12, 0.2, 0),
    ("I082", "Escudo de la última puerta", "armor", "shield", 190, 18, 6, 0.4, 0),
    ("I083", "Diente de lobo", "accessory", "amulet", 8, 2, 0, 0, 0),
    ("I084", "Colgante de cuarzo", "accessory", "amulet", 8, 0, 2, 0, 0),
    ("I085", "Sello del rastreador", "accessory", "charm", 20, 1, 1, 0.3, 0),
    ("I086", "Medallón de bruma", "accessory", "amulet", 35, 0, 5, 0.3, 0),
    ("I087", "Amuleto de sangre pétrea", "accessory", "amulet", 50, 9, 0, 0, 0),
    ("I088", "Talismán del cuervo", "accessory", "charm", 68, 3, 5, 0.4, 0),
    ("I089", "Medallón del eco", "accessory", "amulet", 92, 6, 6, 0, 4),
    ("I090", "Amuleto de luz antigua", "accessory", "amulet", 125, 4, 12, 0.5, 0),
    ("I091", "Sello del umbral eterno", "accessory", "charm", 180, 11, 11, 0.4, 3),
    ("I092", "Anillo de cobre", "accessory", "ring", 8, 1, 1, 0, 0),
    ("I093", "Anillo de agilidad", "accessory", "ring", 18, 0, 0, 0, 6),
    ("I094", "Brújula de exploración", "accessory", "relic", 24, 0, 0, 0.5, 0),
    ("I095", "Sortija de fuerza", "accessory", "ring", 35, 6, 0, 0, 0),
    ("I096", "Sortija de saber", "accessory", "ring", 35, 0, 6, 0, 0),
    ("I097", "Anillo de doble aliento", "accessory", "ring", 55, 4, 4, 0, 3),
    ("I098", "Cronómetro alquímico", "accessory", "artifact", 80, 0, 3, 0, 12),
    ("I099", "Brújula de las estrellas", "accessory", "artifact", 125, 2, 2, 1.0, 0),
    ("I100", "Anillo de la fragua eterna", "accessory", "ring", 185, 12, 12, 0, 5),
]


def dump(name, payload):
    path = ROOT / name
    path.write_text(json.dumps(payload, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(path.name, len(json.dumps(payload)))


def main():
    races = []
    for row in RACES:
        races.append({
            "id": row[0], "name": row[1],
            "physicalMin": row[2], "physicalMax": row[3],
            "physicalGrowMin": row[4], "physicalGrowMax": row[5],
            "magicMin": row[6], "magicMax": row[7],
            "magicGrowMin": row[8], "magicGrowMax": row[9],
            "cooldown": row[10], "range": row[11],
            "bodyFallback": row[12], "portraitFallback": row[13],
            "bodyFile": "Races/" + row[0] + ".png",
            "portraitFile": "Races/" + row[0] + "_portrait.png",
        })
    classes = []
    for row in CLASSES:
        classes.append({
            "id": row[0], "name": row[1], "rank": row[2], "parentId": row[3],
            "attack": row[4], "damageBonus": row[5], "cooldownReduction": row[6],
            "rangeBonus": row[7], "auraDamage": row[8], "auraRangeBonus": row[9],
            "prioritizeAir": row[10], "airDamageBonus": row[11], "attacks": row[12],
            "ability": row[13],
            "iconFile": "Classes/" + row[0] + ".png",
        })
    items = []
    for row in ITEMS:
        items.append({
            "id": row[0], "name": row[1], "slot": row[2], "subtype": row[3],
            "price": row[4], "physical": row[5], "magic": row[6],
            "range": row[7], "cooldownReduction": row[8] / 100.0,
            "iconFile": "Items/" + row[0] + ".png",
        })
    economy = {
        "initialGold": 10,
        "recruitBase": 10,
        "recruitNumerator": 3,
        "recruitDenominator": 2,
        "levelCap": 100,
        "classLevel": 36,
        "specializationLevel": 67,
        "gateHp": 20,
        "companySize": 6,
        "moveAttackLockSeconds": 0.75,
        "minCooldown": 0.35,
        "maxCooldownReduction": 0.40,
        "minRange": 1.0,
        "maxRange": 6.0,
        "resistCap": 0.85,
        "slowCap": 0.50,
        "bossSlowCap": 0.25,
        "vulnerableCap": 0.25,
        "routeGold": {"pass": 1.0, "forest": 1.2, "ridge": 1.4},
        "unlockStars": {"pass": 0, "forest": 5, "ridge": 10},
    }
    dump("v1_races.json", {"schemaVersion": 1, "races": races})
    dump("v1_classes.json", {"schemaVersion": 1, "classes": classes})
    dump("v1_items.json", {"schemaVersion": 1, "items": items})
    dump("v1_economy.json", {"schemaVersion": 1, "economy": economy})
    assert len(races) == 10 and len([c for c in classes if c["rank"] == 1]) == 12
    assert len([c for c in classes if c["rank"] == 2]) == 24 and len(items) == 100


if __name__ == "__main__":
    main()
