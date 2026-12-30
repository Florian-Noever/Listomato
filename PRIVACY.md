# Privacy Policy of Listomato

Listomato does not collect or transmit any personal data. This applies to the Android app, the web version and the desktop apps.

- **Your lists:** They stay on your device, in the web version in the storage of your browser. If the backup of your phone is turned on, Android adds them to it. A shared link holds its list behind the `#`, a part that browsers do not send to the server.
- **Year in review:** The app remembers on your device what you checked off and when, so that the review does not start empty when you turn it on later. This history is never sent anywhere, and the backup of Android leaves it out. To clear it, turn on the review in the settings and open "Your shopping year". Only the picture you share leaves the device, to where you send it.
- **Update check:** The desktop apps ask the public GitHub Releases API (`https://api.github.com/repos/Florian-Noever/Listomato/releases/latest`) once at startup whether there is a newer version. The request sends only a `User-Agent` header with the name and version of the app - no personal data, telemetry, or analytics. You can turn it off in the settings. The Android app and the web version perform no update check.
- **Feedback:** The button in the settings opens a form on GitHub in your browser, and the app itself sends nothing. The address of the form holds the version of the app, your system and the language of the app, so that they are filled in already. You can change them before you send the form. What you send can be read by everybody, and the [privacy statement of GitHub](https://docs.github.com/en/site-policy/privacy-policies/github-general-privacy-statement) applies to it.
- **Web version:** It is hosted on GitHub Pages, where GitHub [logs the IP addresses of visitors for security purposes](https://docs.github.com/en/pages/getting-started-with-github-pages/what-is-github-pages#data-collection). The app itself sends nothing to the server.
- **No accounts or tracking:** The app has no user accounts, ads, or third-party analytics.
- **Deleting your data:** Your data is kept until you delete it. Uninstalling the Android app removes everything it has stored on the phone, while a backup made by Android stays in your Google account and can be deleted there. In the web version, clearing the data of the website in your browser removes everything. The desktop apps keep their files in `%APPDATA%\Listomato` on Windows and `~/.config/Listomato` on Linux, also after they are uninstalled, until you delete the folder.

## Contact

Listomato is developed by Florian Noever. If you have a question about your privacy, please [open an issue](https://github.com/Florian-Noever/Listomato/issues/new).
