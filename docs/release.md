# Releasing

Publishing a release on GitHub with a tag such as `v1.2.0` starts two workflows:

- **Publish Release** builds the installer and a portable copy for Windows, an AppImage for Linux and a signed APK for Android, starts them once, and adds them to the release. Installed copies on Windows and Linux find the new version through `releases.*.json` and load it from the `*-full.nupkg`, so both have to stay in the release.
- **Deploy to GitHub Pages** publishes the web version. Browsers load it in the background and use it from the next start on.

A trial builds and checks everything without uploading it to a release. The files are attached to the run for three days:

```bash
gh workflow run publish.yml
```

## Before the first release

1. **Choose a licence** and make the repository public. GitHub Pages and the updates need it, unless the account has a paid plan.
2. **Check the numbers in share links.** They are frozen from this release on, see [the README](../README.md#share-links).
3. **Create a key for the Android app**, or take the one of another app of yours. Whoever has it can publish updates, and without it nobody can, so keep a copy in a safe place:

   ```bash
   keytool -genkeypair -keystore release.keystore -alias listomato -keyalg RSA -keysize 4096 -validity 10000 -dname "CN=Florian Noever"
   ```

4. **Store it in the secrets** of the repository. With a key from `keytool`, the password of the key is the one of the keystore:

   ```bash
   base64 -w0 release.keystore | gh secret set ANDROID_KEYSTORE
   ```

   ```bash
   gh secret set ANDROID_KEYSTORE_PASSWORD
   ```

   ```bash
   gh secret set ANDROID_KEY_ALIAS --body listomato
   ```

   ```bash
   gh secret set ANDROID_KEY_PASSWORD
   ```

5. **Publish the release**, then choose the branch `gh-pages` in the settings of the repository under Pages.

## Opening links in the Android app

Android opens the links to shared lists in the app instead of the browser once the website confirms that both belong together. For that, the repository `florian-noever.github.io` needs the file `.well-known/assetlinks.json`:

```json
[
  {
    "relation": ["delegate_permission/common.handle_all_urls"],
    "target": {
      "namespace": "android_app",
      "package_name": "io.github.florian_noever.listomato",
      "sha256_cert_fingerprints": ["AA:BB:…"]
    }
  }
]
```

This shows the fingerprint of the key:

```bash
keytool -list -v -keystore release.keystore -alias listomato
```

## Google Play

The store wants an app bundle instead of an APK:

```bash
dotnet publish Listomato.Android -c Release -p:Version=1.2.0 -p:AndroidPackageFormat=aab -p:AndroidKeyStore=true -p:AndroidSigningKeyStore=release.keystore -p:AndroidSigningKeyAlias=listomato -p:AndroidSigningStorePass=env:STORE_PASS -p:AndroidSigningKeyPass=env:KEY_PASS
```

Google signs what it delivers with a key of its own unless you upload yours when you set up the app. With a key of its own, a phone cannot update from the APK on GitHub to the one of the store or back, and `assetlinks.json` needs the fingerprint of that key as well.

- **Title:** "Listomato – Einkaufsliste", in English "Listomato – Shopping List"
- **App ID:** `io.github.florian_noever.listomato`
- **Data safety:** the app collects nothing. Lists stay on the device, and a share link holds its list itself.
