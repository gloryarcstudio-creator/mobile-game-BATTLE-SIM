#!/usr/bin/env python3
"""Writes Unity .meta files with stable GUIDs (md5 of the path) for files under unity/Assets that have none,
so the repo and every copy of the project agree on asset ids. Usage: python3 tools/unity/make-meta.py"""
import hashlib, os, sys
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'unity')
def guid(rel): return hashlib.md5(('battlesim:' + rel).encode()).hexdigest()
def body(rel, is_dir):
    g = guid(rel)
    if is_dir:
        return f"fileFormatVersion: 2\nguid: {g}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    ext = os.path.splitext(rel)[1]
    if ext == '.cs':
        return f"fileFormatVersion: 2\nguid: {g}\nMonoImporter:\n  externalObjects: {{}}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {{instanceID: 0}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    if ext == '.asmdef':
        return f"fileFormatVersion: 2\nguid: {g}\nAssemblyDefinitionImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    if ext == '.shader':
        return f"fileFormatVersion: 2\nguid: {g}\nShaderImporter:\n  externalObjects: {{}}\n  defaultTextures: []\n  nonModifiableTextures: []\n  preprocessorOverride: 0\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    if ext in ('.hlsl', '.cginc'):
        return f"fileFormatVersion: 2\nguid: {g}\nShaderIncludeImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    if ext == '.mm': # an iPhone's own code: for iOS alone
        off = lambda first, more: f"  - first:\n      {first}\n    second:\n      enabled: 0\n      settings:{more}\n"
        return (f"fileFormatVersion: 2\nguid: {g}\nPluginImporter:\n  externalObjects: {{}}\n  serializedVersion: 2\n  iconMap: {{}}\n  executionOrder: {{}}\n  defineConstraints: []\n  isPreloaded: 0\n  isOverridable: 0\n  isExplicitlyReferenced: 0\n  validateReferences: 1\n  platformData:\n"
            + off('Any: ', ' {}') + off('Editor: Editor', '\n        DefaultValueInitialized: true') + "  - first:\n      iPhone: iOS\n    second:\n      enabled: 1\n      settings:\n        AddToEmbeddedBinaries: false\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
    if ext == '.ttf': # letters are drawn as they are needed, from the file itself
        return f"fileFormatVersion: 2\nguid: {g}\nTrueTypeFontImporter:\n  externalObjects: {{}}\n  serializedVersion: 4\n  fontSize: 32\n  forceTextureCase: -2\n  characterSpacing: 0\n  characterPadding: 1\n  includeFontData: 1\n  fontNames: []\n  fallbackFontReferences: []\n  customCharacters: \n  fontRenderingMode: 0\n  ascentCalculationMode: 1\n  useLegacyBoundsCalculation: 0\n  shouldRoundAdvanceValue: 1\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    if ext == '.png': # the app's icon: as it is, at its own size
        return f"fileFormatVersion: 2\nguid: {g}\nTextureImporter:\n  externalObjects: {{}}\n  serializedVersion: 13\n  mipmaps:\n    enableMipMap: 0\n    sRGBTexture: 1\n  isReadable: 1\n  maxTextureSize: 2048\n  nPOTScale: 0\n  alphaUsage: 1\n  alphaIsTransparency: 1\n  textureType: 0\n  textureShape: 1\n  platformSettings:\n  - serializedVersion: 4\n    buildTarget: DefaultTexturePlatform\n    maxTextureSize: 2048\n    textureFormat: -1\n    textureCompression: 0\n    overridden: 0\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    if ext in ('.json', '.txt', '.md', '.bytes'):
        return f"fileFormatVersion: 2\nguid: {g}\nTextScriptImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    return f"fileFormatVersion: 2\nguid: {g}\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
made = 0
for dirpath, dirs, files in os.walk(os.path.join(root, 'Assets')):
    for name in dirs + files:
        if name.endswith('.meta'): continue
        full = os.path.join(dirpath, name); rel = os.path.relpath(full, root).replace(os.sep, '/')
        if os.path.exists(full + '.meta'): continue
        with open(full + '.meta', 'w', newline='\n') as f: f.write(body(rel, os.path.isdir(full)))
        made += 1
print(f'{made} .meta files written')
