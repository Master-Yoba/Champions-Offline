#!/usr/bin/env python3
"""Offline invariants for the frozen content, client and art; no live assertions."""
import argparse, itertools, math
import csv
import hashlib
import importlib.util
import json
from pathlib import Path

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--no-art', action='store_true', help='Skip verifying individual card art bytes in assets/mvp/cards/')
args = parser.parse_args()

ROOT = Path(__file__).resolve().parents[1]
def load(p): return json.loads((ROOT / p).read_text())
def require(condition, message):
    if not condition: raise ValueError(message)
def safe(p):
    target = (ROOT / p).resolve()
    require(target.is_relative_to(ROOT), 'Path outside project')
    return target

manifest = load('content/mvp-manifest.json')
definitions = {c['definitionId']: c for c in manifest['definitions']}
require(len(definitions) == len(manifest['definitions']), 'Duplicate definitions')
groups = [(manifest['player']['initialDeck'], 40), (manifest['scenario']['initialEncounterDeck'], 31), (manifest['scenario']['setAside'], 5)]
deck_ids = set()
for group, total in groups:
    require(sum(c['quantity'] for c in group) == total, 'Wrong deck size')
    require(len({c['definitionId'] for c in group}) == len(group), 'Duplicate deck entry')
    for row in group:
        require(row['definitionId'] in definitions and isinstance(row['quantity'], int) and row['quantity'] > 0, 'Invalid card/quantity')
        require(row['definitionId'] not in deck_ids, 'Card occurs in more than one initial zone')
        deck_ids.add(row['definitionId'])
faces = manifest['player']['identityFaces'] + manifest['scenario']['villainStages'] + manifest['scenario']['mainSchemeFaces']
require(set(definitions) == deck_ids | set(faces), 'Reachable definitions not accounted for')
require(not set(definitions) & set(manifest['scenario']['excludedDefinitions']), 'Excluded content in recipe')
for link in manifest['scenario']['reachability']:
    require(link['from'] in definitions and all(t in definitions for t in link['to']), 'Unresolved content reference')
if (ROOT / 'research/evidence/api_deck-builder_catalog.json').exists():
    for row in manifest['sources']:
        require(hashlib.sha256(safe(row['path']).read_bytes()).hexdigest() == row['sha256'], 'Content source changed')
    catalog = load('research/evidence/api_deck-builder_catalog.json')
    hero = next(h for h in catalog['heroes'] if h['name'] == 'Spider-Man')
    deck = {c['definitionId']: c['quantity'] for c in manifest['player']['initialDeck']}
    for row in hero['signatureCards']:
        require(deck[row['id']] == row['signatureQuantity'], 'Signature quantity mismatch')
    cards = {c['id']: c for c in catalog['cards'] + hero['signatureCards']}
    for card_id, quantity in deck.items():
        require(cards[card_id]['aspect'] in ['Hero', 'Justice', 'Basic'], 'Wrong aspect')
        require(quantity <= cards[card_id]['maxPerDeck'], 'Illegal quantity')
coverage = list(csv.DictReader((ROOT / 'content/coverage.csv').open()))
require({r['definition_id'] for r in coverage} == set(definitions), 'Coverage inventory incomplete')
for card_id in definitions:
    require(any(r['definition_id'] == card_id and r['branch'] == 'normal-resolution' for r in coverage), 'Missing normal branch')
    if card_id in {c['definitionId'] for c in groups[1][0] + groups[2][0]}:
        require(any(r['definition_id'] == card_id and r['branch'].startswith('boost-') for r in coverage), 'Missing boost branch')
art = load('assets/mvp/asset-map.json') if (ROOT / 'assets/mvp/asset-map.json').exists() else None
pinned = {r['definitionId'] for r in art['resources']} if art else set()
if not args.no_art:
    require(art is not None, 'Missing assets/mvp/asset-map.json')
    require(set(definitions) <= pinned, 'Missing MVP card art')
    for row in art['resources']:
        data = safe(row['path']).read_bytes()
        require(len(data) == row['bytes'] and hashlib.sha256(data).hexdigest() == row['sha256'], 'Art hash mismatch')
        # The host serves a file with its extension's type: a live WebP is pinned as .webp, other card art as .jpg.
        if row['path'].startswith('assets/mvp/cards/'):
            kind = 'image/webp' if data[:4] == b'RIFF' and data[8:12] == b'WEBP' else 'image/jpeg' if data[:3] == b'\xff\xd8\xff' else None
            require(kind == row['contentType'] and Path(row['path']).suffix == {'image/webp': '.webp', 'image/jpeg': '.jpg'}.get(kind), 'Art type differs from its bytes or extension: ' + row['path'])
# Supported content (content/supported.json and friends), mirroring the engine's Catalog.
supported = load('content/supported.json')
require(supported['schemaVersion'] == 2, 'Unsupported supported.json schema')
sources = load('content/cards/sources.json')['packs']
pool = {}
# A pack with "playerCards": false is loaded for encounter content only (C6.0).
encounter_only = {p['code'] for p in supported['packs'] if p.get('playerCards') is False}
for pack in supported['packs']:
    data = (ROOT / f"content/cards/{pack['code']}.json").read_bytes()
    require(hashlib.sha256(data).hexdigest() == sources[pack['code']]['sha256'], 'Card snapshot changed: ' + pack['code'])
    for card in json.loads(data): pool[card['code']] = card
# Card corrections (content/card-corrections.json), applied as the engine's Catalog applies them. An entry
# names a pinned card, gives its reason and still changes the pinned data (a MarvelCDB refresh may fix it).
corrections = load('content/card-corrections.json')
require(corrections['schemaVersion'] == 1, 'Unsupported card-corrections.json schema')
for code, entry in corrections['cards'].items():
    require(code in pool, 'Card correction for a card outside the loaded packs: ' + code)
    require(entry.get('reason', '').strip(), 'Card correction without a reason: ' + code)
    require(any(pool[code].get(k) != v for k, v in entry['fields'].items()), 'Card correction no longer changes the pinned data: ' + code)
    pool[code] = {**pool[code], **entry['fields']}
identities ={i['id']: i for i in load('content/identities.json')['identities']}
scenario_data = load('content/scenarios.json')
scenarios = {x['id']: x for x in scenario_data['scenarios']}
for rule in scenario_data['moduleChoiceRules']:
    name = rule['scenario']
    per_player = rule['moduleChoiceCountPerPlayer']
    base = rule['moduleChoiceCount']
    choices = rule['moduleChoicePool']
    require(base >= 0 and per_player in (0, 1) and len(choices) == len(set(choices)) >= base + 4 * per_player, 'Invalid choice pool: ' + name)
    require(all(m in supported['clientModuleIds'] and m not in supported['optionalEncounters'] and any(c.get('set_code') == m for c in pool.values()) for m in choices), 'Invalid modular set: ' + name)
    for entry in supported['scenarios']:
        if entry['scenario'] == name:
            entry.update(moduleCount=base + per_player, extraModulePerSeat=bool(per_player), allowedModules=choices)
decks = {d['id']: d for d in load('content/decks.json')['decks']}
encounter_types = {'attachment', 'minion', 'treachery', 'side_scheme', 'environment', 'obligation', 'support'}
reachable = set(supported['optionalEncounters'].values())
for entry in supported['identities']:
    identity = identities[entry['identity']]
    # A progressing identity's later versions (Ironheart) are its identity cards too.
    faces = [identity['heroFace'], identity['alterEgoFace'], identity['obligation'], *[f for version in identity.get('versions', []) for f in version], *identity.get('companion', [])]
    if identity.get('secondHeroFace'): faces.append(identity['secondHeroFace'])
    for face in faces: require(face in pool, 'Unknown identity card ' + face)
    reachable |= set(faces)
    identity_sets = {identity[key] for key in ('nemesisSet', 'invocationSet', 'weatherSet', 'setAsideSet') if identity.get(key)}
    reachable |= {c for c, card in pool.items() if card.get('set_code') in identity_sets}
    hero_set = pool[identity['heroFace']]['set_code']
    for deck_id in entry['decks']:
        deck = decks[deck_id]; cards = deck['cards']
        require(deck['identity'] == entry['identity'], 'Deck belongs to another identity: ' + deck_id)
        # Rules Reference Appendix I: 40-50 cards; the identity's own cards in their exact
        # quantities; one aspect plus basic cards; at most 3 copies by title, 1 of a unique card.
        # Permanent cards do not count toward the size (Iceman's six Frostbite copies).
        require(40 <= sum(q for c, q in cards.items() if not pool[c].get('permanent')) <= 50, 'Deck size outside 40-50: ' + deck_id)
        # A two-sided card listed as one row (Vision's mass form, 26002) counts once: its faces 26002a and 26002b are not deck cards;
        # nor is an identity's other card (SP//dr's Suit support and upgrade sides).
        signature = {c: card['quantity'] for c, card in pool.items() if card.get('set_code') == hero_set and card['type_code'] not in ('hero', 'alter_ego', 'obligation')
                     and not (c[-1] in 'ab' and c[:-1] in pool) and c not in faces}
        require(all(cards.get(c) == q for c, q in signature.items()), 'Identity cards not in exact quantities: ' + deck_id)
        by_title = {}
        # Some identities allow extra cards from other aspects by type and trait.
        off = identity.get('offAspectCards', {})
        def off_aspect(card):
            traits = (card.get('traits') or '').rstrip('.').split('. ')
            return card['type_code'] == off.get('type') and (not off['traits'] or any(t in off['traits'] for t in traits))
        # An identity's separately filed set-aside kit (Iceman's Frostbite) is an identity card, not an aspect card.
        set_aside = {c for c, card in pool.items() if card.get('set_code') == identity.get('setAsideSet')}
        others = sum(q for c, q in cards.items() if c not in signature and c not in set_aside and pool[c].get('faction_code') not in (deck['aspect'], deck.get('aspect2'), 'basic') and off_aspect(pool[c]))
        if others and off.get('optionalFullTitles'):
            titles = {}
            for code, copies in cards.items():
                card = pool[code]
                if card.get('faction_code') in ('basic', 'hero', deck['aspect']) or not off_aspect(card):
                    continue
                title = card['name']
                titles[title] = titles.get(title, 0) + copies
            require(len(titles) == off['optionalFullTitles'], 'Incorrect number of off-aspect titles: ' + deck_id)
            for code in cards:
                card = pool[code]
                if card['name'] in titles:
                    require(titles[card['name']] == card.get('deck_limit', 3), 'Incomplete off-aspect title: ' + code)
        require(off.get("count") is None or others <= off["count"], f'{others} off-aspect cards exceed limit: {deck_id}')
        for code, quantity in cards.items():
            card = pool[code]; faction = card.get('faction_code')
            # A two-aspect deck (Spider-Woman) names its second aspect as aspect2.
            # Adam Warlock (aspectCount 4, deck aspect "all") takes cards of every aspect.
            all_aspects = identity.get('aspectCount') == 4
            require(code in signature or code in set_aside or faction in (deck['aspect'], deck.get('aspect2'), 'basic') or all_aspects and faction in ('aggression', 'justice', 'leadership', 'protection', 'pool') or off_aspect(card), f'{code} is neither {deck["aspect"]}, basic nor an identity card: {deck_id}')
            # Required identity quantities override the general title limit (Wakanda Forever: five).
            if code in signature: continue
            if card.get('is_unique'):
                hero = pool[identity['heroFace']]
                names = {hero.get('subname', ''), pool[identity['alterEgoFace']]['name']} - {''}
                subtitle = card.get('subname', '')
                require(not (card['name'] in names or subtitle and (subtitle in names or subtitle == hero['name'])), 'Unique ally matches identity: ' + deck_id)
                require(quantity <= 1, 'Too many copies of ' + code)
                # Unique cards are outside the title limit (DeckRules groups !Unique titles): two distinct
                # uniques may share a title (Ghost-Spider's two Spider-Man allies).
                continue
            by_title[card['name']] = by_title.get(card['name'], 0) + quantity
            require(quantity <= (1 if all_aspects else card.get('deck_limit', 3)), 'Too many copies of ' + code)
        # The title limit is the printed deck limit of the title's non-unique codes (DeckRules: six Frostbite copies).
        require(all(n <= min(pool[c].get('deck_limit', 3) for c in cards if pool[c]['name'] == t and not pool[c].get('is_unique')) for t, n in by_title.items()), 'More than the deck limit copies of a title: ' + deck_id)
        if identity.get('aspectCount') == 4:
            per = [sum(q for c, q in cards.items() if c not in signature and pool[c].get('faction_code') == a) for a in ('aggression', 'justice', 'leadership', 'protection', 'pool')]
            per = [n for n in per if n]
            require(len(per) == 4 and len(set(per)) == 1, f'Unequal aspects {per}: {deck_id}')
        reachable |= set(cards)
# A scenario lists its module combinations or takes any moduleCount distinct sets from the
# modular pool except its own (its set-aside sets included) and its excludedModules; its default combination first, then
# pool order (engine Catalog). A scenario checked by rule (modulesByRule: The Hood) lists its default only.
def module_pool(entry):
    scenario = scenarios[entry['scenario']]
    own = set(scenario['encounterSets']) | {s for sets in scenario['difficultySets'].values() for s in sets} | {s for v in scenario.get('villains', []) for s in v.get('encounterSets', [])} | set(scenario.get('setAsideSets', []))
    return [m for m in supported.get('modularSets', []) if m not in own and m not in scenario.get('excludedModules', []) and m in entry.get('allowedModules', supported['modularSets']) and m not in entry.get('excludedModules', [])]
def module_choices(entry):
    if 'moduleCount' not in entry: return entry['modules']
    scenario = scenarios[entry['scenario']]
    available = module_pool(entry)
    require(0 <= entry['moduleCount'] <= len(available), 'Too many modular sets for ' + entry['scenario'])
    if entry.get('extraModulePerSeat'):
        require(entry['moduleCount'] + 3 <= len(available), 'Too few modular sets for four seats: ' + entry['scenario'])
    if entry.get('modulesByRule'):
        default = scenario['defaultModules']
        require(len(set(default)) == len(default) and entry['moduleCount'] <= len(default) <= entry.get('maxModuleCount', entry['moduleCount']) and set(default) <= set(available), 'Default modular sets outside the rule: ' + entry['scenario'])
        return [list(default)]
    combos = [list(c) for c in itertools.combinations(available, entry['moduleCount'])]
    preferred = next((c for c in combos if sorted(c) == sorted(scenario.get('defaultModules', []))), None)
    return combos if preferred is None else [list(scenario['defaultModules'])] + [c for c in combos if c is not preferred]
# Index once so each modular combination visits only its encounter cards.
environment_backs = {c.get('linked_to_code') for c in pool.values() if c['type_code'] == 'environment'}
encounters_by_set = {}
for code, card in pool.items():
    if card['type_code'] in encounter_types and not (code in environment_backs and card['type_code'] == 'attachment'):
        encounters_by_set.setdefault(card.get('set_code'), {})[code] = card['quantity']
for optional in supported['optionalEncounters']:
    require(optional in supported['clientModuleIds'], 'Optional set without client id: ' + optional)
    require(optional not in supported['modularSets'], 'Optional set counted as required: ' + optional)
    reachable.update(encounters_by_set.get(optional, {}))
choices = {entry['scenario']: module_choices(entry) for entry in supported['scenarios']}
# Alternative sets (Standard II, Expert II) replace a difficulty set in any scenario requiring it; checked by rule.
alternatives = supported.get('alternativeSets', [])
require(all(a['replaces'] in ('standard', 'expert') and any(c.get('set_code') == a['set'] for c in pool.values()) for a in alternatives), 'Unknown alternative set')
def offered_alternatives(scenario, difficulty): return [a for a in alternatives if a['replaces'] in scenario['difficultySets'][difficulty]]
require(all(m in supported['clientModuleIds'] for m in supported.get('modularSets', [])), 'Modular set without a client id')
for entry in supported['scenarios']:
    scenario = scenarios[entry['scenario']]
    # One villain's stages, or several villains each with their own encounter sets (The Wrecking Crew).
    villains = scenario.get('villains') or [{'stages': scenario['villainStages'], 'encounterSets': []}]
    for difficulty in entry['difficulties']:
        for villain in villains: reachable |= set(villain['stages'][difficulty])
        for modules in choices[entry['scenario']]:
            sets = set(scenario['encounterSets']) | set(scenario['difficultySets'][difficulty]) | set(modules) | {s for v in villains for s in v.get('encounterSets', [])}
            encounter = {}
            for group in sets:
                encounter.update(encounters_by_set.get(group, {}))
            for code, quantity in scenario.get('encounterCardQuantities', {}).items():
                require(code in encounter and isinstance(quantity, int) and quantity >= 0, 'Invalid scenario encounter quantity override: ' + code)
                if quantity == 0: encounter.pop(code)
                else: encounter[code] = quantity
            reachable |= set(encounter)
            require(all(m in supported['clientModuleIds'] for m in modules), 'Module without a client id: ' + ','.join(modules))
        # The scenario's set-aside modular sets (The Hood) reach play when it shuffles them in.
        if scenario.get('modulesSetAside'): reachable |= {c for c, card in pool.items() if card.get('set_code') in module_pool(entry) and card['type_code'] in encounter_types}
        for alternative in offered_alternatives(scenario, difficulty):
            quantities = alternative.get('cardQuantities', {}).get(difficulty, {})
            reachable |= {c for c, card in pool.items() if card.get('set_code') == alternative['set'] and card['type_code'] in encounter_types and quantities.get(c, 1) > 0}
    # Cards the scenario starts set aside (Taskmaster's Captive allies) reach play through card effects.
    reachable |= set(scenario.get('setAside', []))
    for stage in set(scenario['mainSchemeStages']).union(*(scenario.get(f'mainSchemeStage{i}Options', {}).values() for i in (1, 2))):
        reachable.add(stage)
        if not scenario.get('mainSchemeStage1Options') and stage.endswith('b') and stage[:-1] + 'a' in pool: reachable.add(stage[:-1] + 'a')
# Every player card of a loaded pack is reachable through deck import (C4), not only precon cards.
hero_sets = {pool[identities[e['identity']]['heroFace']]['set_code'] for e in supported['identities']}
# A hero set's cards belong to that hero whatever their aspect (Spider-Woman's Venom Blast), as in DeckRules.
leader_sets = {card.get('set_code') for card in pool.values() if card['type_code'] == 'leader'}
all_hero_sets = {card.get('set_code') for card in pool.values() if card['type_code'] == 'hero'}
for rule in supported.get('aspectEncounters', []):
    reachable |= {c for c, card in pool.items() if card.get('set_code') == rule['set']}
reachable |= {c for c, card in pool.items() if card['type_code'] not in ('hero', 'alter_ego') and card.get('pack_code') not in encounter_only and card.get('set_code') not in leader_sets
              and (card.get('faction_code') in ('aggression', 'justice', 'leadership', 'protection', 'pool', 'basic') and card.get('set_code') not in all_hero_sets - hero_sets
                   or card.get('faction_code') in ('hero', 'aggression', 'justice', 'leadership', 'protection', 'pool') and card.get('set_code') in hero_sets)}
reachable |= {c for c, card in pool.items() if card.get('set_code') in supported['modularSets'] and card.get('text', '').startswith('Linked (')}
# Campaign mode (G2): the campaign-only cards of a pack with a campaign.
campaigns_path = ROOT / 'content/campaigns.json'
campaigns = json.loads(campaigns_path.read_text())['campaigns'] if campaigns_path.exists() else []
campaign_packs = {c['pack'] for c in campaigns}
campaign_sets = {code for campaign in campaigns for code in campaign.get('encounterSets', [])}
reachable |= {c for c, card in pool.items() if card.get('set_code') in campaign_sets and card['type_code'] in encounter_types}
reachable |= {c for c, card in pool.items() if card.get('faction_code') == 'campaign' and card.get('pack_code') in campaign_packs}
reachable |= {c[:-1] + suffix for c in list(reachable) for suffix in ('b', 'c') if pool[c]['type_code'] in ('villain', 'environment', 'attachment') and c.endswith('a') and c[:-1] + suffix in pool}
require(reachable <= set(pool), 'Supported cards outside the loaded packs')
require(set(definitions) <= reachable, 'MVP cards no longer supported')
if not args.no_art:
    missing_art = sorted(reachable - pinned)
    require(not missing_art, 'Supported cards without pinned art: ' + ', '.join(missing_art))

spec = importlib.util.spec_from_file_location('fetch_client', ROOT / 'scripts/fetch-client.py')
module = importlib.util.module_from_spec(spec); spec.loader.exec_module(module)
current = load('vendor/client/current.json')['snapshotId']
module.verify(safe('vendor/client/' + current))
decks = sum(len(i['decks']) for i in supported['identities'])
setups = decks * sum(len(x['difficulties']) * len(choices[x['scenario']]) for x in supported['scenarios'])
# Counted by rule: every module choice a modulesByRule scenario allows, times each difficulty's alternative-set choices.
def edition_count(scenario, difficulty):
    offered = offered_alternatives(scenario, difficulty)
    return math.prod(1 + sum(a['replaces'] == group for a in offered) for group in {a['replaces'] for a in offered})
def encounter_count(entry):
    scenario = scenarios[entry['scenario']]
    pairs = math.prod(len(scenario.get(f'mainSchemeStage{i}Options', [None])) for i in (1, 2))
    if not entry.get('modulesByRule'):
        return pairs * len(choices[entry['scenario']])
    sizes = range(entry['moduleCount'], entry.get('maxModuleCount', entry['moduleCount']) + 1)
    return pairs * sum(math.comb(len(module_pool(entry)), size) for size in sizes)
counted = decks * sum(encounter_count(x)
                      * edition_count(scenarios[x['scenario']], d) for x in supported['scenarios'] for d in x['difficulties'])
art_summary = f'{len(art["resources"])} pinned art assets' if (art and not args.no_art) else 'art check skipped (--no-art)'
print(f'Content verified: MVP manifest {len(definitions)} definitions/faces (40/31/5, coverage branches); {setups} listed setups ({counted} with the choices checked by rule), {len(reachable)} supported cards, legal decks, {art_summary}')
