"""Build a standalone workbench from the serialized Unity scene (Python 3.10+)."""

import argparse
import base64
from collections import Counter, defaultdict
import hashlib
import json
from pathlib import Path
import re


HERE = Path(__file__).resolve().parent
SCENE = 'Assets/Shoreless/01_Shoreless.unity'
COAST = 'Level 01 - Paper grid'
TOWER = {'Reality tower - 02 to 05': 'reality', 'Illusion tower - 02 to 05': 'illusion'}
MAP_TYPES = {'Terrain': 'terrain', 'Common stone': 'terrain',
             'Blue platforms - reality only': 'blue', 'Red platforms - illusion only': 'red'}
CONTEXT = ('Coast - ', 'Atmosphere - ', 'Connector to ', 'Props - ', 'Structure - ', 'Exit - ')
DECORATIONS = ('barrel', 'crate_32', 'sack', 'rubble', 'bones', 'cobweb_left')
PLATFORM = '332b6a3a203b8864781deedd38c5c5eb'
TRIGGER = 'cab75f8133ce9ab43bda3dd224dd5255'
AXE = '78da478e01fb0dd4d947681e4c78123d'


def field(body, key, default=''):
    match = re.search(rf'^  {key}: (.*)$', body, re.M)
    return match[1] if match else default


def refs(value, key):
    match = re.search(rf'{key}: ([\w-]+)', value)
    return match[1] if match else None


def xy(value):
    return [float(match[1]) if (match := re.search(rf'{axis}: ([-+.\deE]+)', value)) else 0
            for axis in ('x', 'y')]


def export(project, catalog_guids=()):
    source = (project / SCENE).read_bytes()
    guid_paths = {}
    for meta in (project / 'Assets').rglob('*.meta'):
        guid = refs(meta.read_text(encoding='utf-8-sig', errors='replace'), 'guid')
        if guid:
            guid_paths[guid] = meta.relative_to(project).as_posix().removesuffix('.meta')

    sections = {}
    textures = {}
    materials = {}
    material_use = defaultdict(Counter)
    blocks = defaultdict(dict)
    for kind, identifier, body in re.findall(
            r'^--- !u!(\d+) &(-?\d+)(?: stripped)?\n(.*?)(?=^--- !u!|\Z)',
            source.decode('utf-8-sig').replace('\r\n', '\n'), re.M | re.S):
        blocks[kind][identifier] = body
    transforms = blocks['4'] | blocks['224']
    game_objects = {i: field(b, 'm_Name') for i, b in blocks['1'].items()}
    by_go = {refs(field(b, 'm_GameObject'), 'fileID'): i for i, b in transforms.items()}

    def parents(t):
        if t not in transforms:
            return []
        b = transforms[t]
        return parents(refs(field(b, 'm_Father'), 'fileID')) + [t]

    def names(chain):
        return [game_objects.get(refs(field(transforms[t], 'm_GameObject'), 'fileID'), '') for t in chain]

    def world(t):
        point, scale = [0, 0], [1, 1]
        for item in parents(t):
            b = transforms[item]
            loc = xy(field(b, 'm_LocalPosition'))
            size = xy(field(b, 'm_LocalScale', '{x: 1, y: 1}'))
            point = [point[i] + loc[i] * scale[i] for i in range(2)]
            scale = [scale[i] * size[i] for i in range(2)]
        return point, scale

    def texture(path):
        if path and path.lower().endswith('.png') and (project / path).is_file():
            if path not in textures:
                payload = base64.b64encode((project / path).read_bytes()).decode('ascii')
                textures[path] = f'data:image/png;base64,{payload}'
            return path
        return None

    def material(guid):
        if guid not in materials:
            path = guid_paths.get(guid, '')
            if not path or not (project / path).is_file():
                raise ValueError(f'Tile asset missing for GUID {guid}')
            b = (project / path).read_text(encoding='utf-8-sig')
            sprite_ref = field(b, 'm_Sprite')
            if not sprite_ref:
                match = re.search(r'\{fileID: -?\d+, guid: [a-f\d]+, type: 3\}', b)
                sprite_ref = match[0] if match else ''
            sprite_path = guid_paths.get(refs(sprite_ref, 'guid'))
            materials[guid] = {'path': path, 'name': Path(path).stem, 'texture': texture(sprite_path),
                               'collider': field(b, 'm_ColliderType', 'custom')}
        return guid

    def locate(t):
        chain = parents(t)
        parts = names(chain)
        for i, name in enumerate(parts):
            if name == COAST:
                return '01', 'coast', chain[i], parts
            if name in TOWER and len(parts) > i + 1:
                number = parts[i + 1][:2]
                if number in ('02', '03', '04', '05'):
                    return number, TOWER[name], chain[i + 1], parts
        return None

    def view(number, realm, root):
        section = sections.setdefault(number, {'id': number, 'views': {}})
        return section['views'].setdefault(realm, {'origin': world(root)[0], 'root': '/'.join(names(parents(root))),
                                                 'layers': {}, 'context': [], 'objects': []})

    def grid_cells(body):
        raw = body.split('  m_TileAssetArray:', 1)[1].split('  m_TileSpriteArray:', 1)[0]
        indexed = [refs(line, 'guid') for line in raw.splitlines() if 'm_Data:' in line]
        parsed = re.findall(r'  - first: \{x: (-?\d+), y: (-?\d+), z: 0\}\n'
                            r'    second:\n      serializedVersion: 2\n      m_TileIndex: (\d+)', body)
        return [[int(x), int(y), material(indexed[int(idx)])] for x, y, idx in parsed]

    used_tiles = defaultdict(set)
    for body in blocks['1839735485'].values():
        go = refs(field(body, 'm_GameObject'), 'fileID')
        for _, _, guid in grid_cells(body):
            used_tiles[guid].add(game_objects.get(go, ''))

    for identifier, b in blocks['1839735485'].items():
        go = refs(field(b, 'm_GameObject'), 'fileID')
        t = by_go.get(go)
        location = locate(t)
        if not location:
            continue
        number, realm, root, parts = location
        name = parts[-1]
        kind = MAP_TYPES.get(name)
        if not kind and not name.startswith(CONTEXT) and name not in ('Fixtures', 'Mechanisms'):
            continue
        if not kind and field(blocks['1'][go], 'm_IsActive') != '1':
            continue
        data = view(number, realm, root)
        cells = grid_cells(b)
        decoration = (name.startswith(('Coast - ', 'Props - ', 'Atmosphere - ')) and
                      name != 'Atmosphere - reflected light' and world(t) == world(root))
        if kind:
            if world(t) != world(root):
                raise ValueError(f'Editable map {name} does not use the section grid')
            data['layers'][kind] = {'id': identifier, 'path': '/'.join(parts), 'cells': cells}
            material_use[kind].update(guid for _, _, guid in cells)
        elif decoration:
            data['layers']['decor-' + identifier] = {'id': identifier, 'path': '/'.join(parts), 'cells': cells}
            if name == 'Coast - harbour props' or name.startswith('Atmosphere - '):
                data['decorationLayer'] = 'decor-' + identifier
        elif cells and world(t) == world(root):
            data['context'].extend(cells)

    maps_by_go = {refs(field(b, 'm_GameObject'), 'fileID'): b for b in blocks['1839735485'].values()}
    children = defaultdict(list)
    for t, b in transforms.items():
        children[refs(field(b, 'm_Father'), 'fileID')].append(t)

    def point(t, origin):
        return [round(a - b, 4) for a, b in zip(world(t)[0], origin)]

    for identifier, b in blocks['114'].items():
        script = refs(field(b, 'm_Script'), 'guid')
        if script not in (PLATFORM, TRIGGER, AXE):
            continue
        go = refs(field(b, 'm_GameObject'), 'fileID')
        t = by_go.get(go)
        location = locate(t)
        if not location:
            continue
        number, realm, root, parts = location
        data = view(number, realm, root)
        origin = data['origin']
        obj = {'id': identifier, 'path': '/'.join(parts), 'name': parts[-1], 'kind': 'hazard',
               'at': point(t, origin), 'editable': False}
        if script == PLATFORM:
            destination = refs(field(b, 'destination'), 'fileID')
            tied_to_water = refs(field(b, 'water'), 'fileID') != '0'
            has_fixed_route = not tied_to_water or field(b, 'followWaterWithoutLimits', '0') != '1'
            peers = [t] + children[t]
            cells = []
            for child in peers:
                layer = maps_by_go.get(refs(field(transforms[child], 'm_GameObject'), 'fileID'))
                if layer and child != t and not game_objects[refs(field(transforms[child], 'm_GameObject'), 'fileID')].startswith('Editable platform'):
                    continue
                if layer:
                    offset = point(child, world(t)[0])
                    cells.extend([[x + offset[0], y + offset[1], guid] for x, y, guid in grid_cells(layer)])
            obj.update(kind='float' if tied_to_water else 'platform',
                       name=parts[-2] if parts[-1] == 'Platform' else parts[-1], cells=cells,
                       scale=world(t)[1], speed=float(field(b, 'speed', '3.5')),
                       editable=not tied_to_water and destination in transforms)
            if has_fixed_route and destination in transforms:
                obj.update(to=point(destination, origin), destinationId=destination)
        elif script == TRIGGER:
            action = int(field(b, 'action', '0'))
            kind = {0: 'gate', 2: 'flood', 3: 'flood', 4: 'checkpoint', 5: 'finish',
                    6: 'checkpoint', 7: 'checkpoint', 8: 'dialogue'}.get(action, 'trigger')
            obj.update(kind=kind, action=action, stage=int(field(b, 'section', '0')),
                       name=parts[-2] if parts[-1].endswith('trigger') else parts[-1], editable=action in (4, 6))
        data['objects'].append(obj)

    # The actual entry object remains read-only, as do water and traps.
    for go, name in game_objects.items():
        if name not in ('Player - prototype', 'Coastal tower gate anchor'):
            continue
        t = by_go[go]
        data = sections['01']['views']['coast']
        kind = 'spawn' if name.startswith('Player') else 'gate'
        if kind == 'gate' and any(obj['kind'] == 'gate' for obj in data['objects']):
            continue
        data['objects'].append({'id': t, 'name': name, 'kind': kind, 'at': point(t, data['origin']), 'editable': False})

    palette = {}
    for label, match in [('grey', '/Shoreless/Tiles/crypt_terrain_stone_singles_terrain_255.asset'),
                         ('green', '/FullDungeon/Tiles/mossy/terrain_stone/terrain_255.asset'),
                         ('blue', '/Tower State Art/Blue plank 255.asset'),
                         ('red', '/Tower State Art/Crimson plank 255.asset'),
                         ('orange', '/FullDungeon/Tiles/ember/terrain_stone/terrain_004.asset')]:
        guid = next((g for g, path in guid_paths.items() if path.endswith(match)), None)
        if not guid:
            category = 'terrain' if label in ('green', 'grey') else label
            guid = material_use[category].most_common(1)[0][0]
        palette[label] = material(guid)

    guid_by_path = {path: guid for guid, path in guid_paths.items()}
    decoration_palette = {
        realm: {name: material(guid_by_path[f'Assets/TidePassages/FullDungeon/Tiles/{color}/props/{name}.asset'])
                for name in DECORATIONS}
        for realm, color in [('coast', 'crypt'), ('reality', 'mossy'), ('illusion', 'ember')]
    }
    decoration_catalog = {guid: sorted(layers) for guid, layers in used_tiles.items()}
    for guid in catalog_guids:
        if guid in guid_paths and (project / guid_paths[guid]).is_file():
            decoration_catalog.setdefault(material(guid), [])
    for props in decoration_palette.values():
        for guid in props.values():
            decoration_catalog.setdefault(guid, [])
    ember_dir = 'Assets/TidePassages/FullDungeon/Tiles/ember/terrain_stone/'
    ember_materials = {}
    for guid, entry in list(materials.items()):
        tile = re.search(r'terrain_(\d+)\.asset$', entry['path'])
        if tile and ('/terrain_stone/' in entry['path'] or '_terrain_stone_singles_' in entry['path']):
            name = 'terrain_' + tile[1] + '.asset'
            counterpart = guid_by_path.get(ember_dir + name, guid_by_path[ember_dir + 'terrain_255.asset'])
            ember_materials[guid] = material(counterpart)

    for number, section in sections.items():
        coords = [(x, y) for data in section['views'].values() for layer in data['layers'].values()
                  for x, y, _ in layer['cells']]
        coords += [tuple(obj['at']) for data in section['views'].values() for obj in data['objects']]
        limits = [min(x for x, _ in coords), min(y for _, y in coords), max(x for x, _ in coords), max(y for _, y in coords)]
        section['bounds'] = [int(limits[0]) - 3, int(limits[1]) - 4, int(limits[2]) + 4, int(limits[3]) + 5]
    assert set(sections) == {'01', '02', '03', '04', '05'}
    assert len(sections['01']['views']['coast']['layers']['terrain']['cells']) > 500

    backgrounds = 'Assets/Shoreless/Art/Backgrounds'
    return {'source': {'project': 'Shoreless-2d-platform-game', 'scene': SCENE,
                       'sha256': hashlib.sha256(source).hexdigest()},
            'sections': dict(sorted(sections.items())), 'materials': materials,
            'palette': palette, 'emberMaterials': ember_materials, 'decorationPalette': decoration_palette,
            'decorationCatalog': decoration_catalog,
            'coin': texture('Assets/TidePassages/FullDungeon/Sprites/crypt/animated/coin_spin/frames/coin_spin_0.png'),
            'scenery': {'coast': texture(f'{backgrounds}/Lighthouse/L0_StormSky.png'),
                                          'tower': texture(f'{backgrounds}/Tower/L1_Tower_MidArches.png')},
            'textures': textures}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('project', type=Path)
    parser.add_argument('output', type=Path)
    parser.add_argument('--compatible-draft', action='append', default=[], metavar='SHA256')
    parser.add_argument('--catalog-from', type=Path, help='Keep available tile assets from an earlier workbench HTML')
    parser.add_argument('--visual-rebase', type=Path, help='Prior draft digest and exact visual tile substitutions')
    args = parser.parse_args()
    catalog_guids = []
    if args.catalog_from:
        previous = args.catalog_from.read_text(encoding='utf-8')
        match = re.search(r'<script id="baseline" type="application/json">(.*?)</script>', previous, re.S)
        if not match:
            parser.error('--catalog-from must be a built workbench HTML file')
        catalog_guids = json.loads(match[1]).get('decorationCatalog', {})
    data = export(args.project, catalog_guids)
    if any(not re.fullmatch('[0-9a-f]{64}', digest) for digest in args.compatible_draft):
        parser.error('--compatible-draft requires a lowercase scene SHA-256')
    data['compatibleDrafts'] = args.compatible_draft
    if args.visual_rebase:
        data['visualRebase'] = json.loads(args.visual_rebase.read_text(encoding='utf-8'))
    template = (HERE / 'index.html').read_text(encoding='utf-8')
    output = template.replace('/* WORKBENCH_CSS */', (HERE / 'styles.css').read_text(encoding='utf-8'))
    output = output.replace('/* WORKBENCH_DATA */', json.dumps(data, ensure_ascii=False).replace('<', r'\u003c'))
    output = output.replace('/* WORKBENCH_JS */', (HERE / 'editor.js').read_text(encoding='utf-8'))
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(output, encoding='utf-8', newline='\n')
    for k, section in data['sections'].items():
        print(k, {realm: (sum(len(layer['cells']) for layer in d['layers'].values()), len(d['objects']))
                  for realm, d in section['views'].items()})


if __name__ == '__main__':
    main()
