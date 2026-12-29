# 💰 Rock Band 2 Money Editor (2025)

**Rock Band 2 Money Editor** is a Windows application that lets you edit the money and names of individual characters in your Rock Band 2 save. You can now see the entire roster, give each character a different balance, or max everyone out with one click.

![Rock Band 2 Money Editor](https://nemosnautilus.com/money/money_new.png)

## Supported save files

| Platform | File to open |
| --- | --- |
| Xbox 360 | `band` |
| PlayStation 3 (RPCS3) | `RB2.SAV` |

For Xbox 360 saves, keep `KV.bin` in the same folder as the editor executable. The editor needs it to sign the modified save.

Wii saves aren't supported yet. If you're a Wii player and want to help me add support, get in touch!

> [!WARNING]
> **Make your own backup before editing.** The editor creates a `.bak` copy beside your save before replacing it for the first time. If that backup already exists, the editor leaves it alone. I can't restore a corrupted save.

## How to use it

1. Click **Open File** or drag your save onto the editor window.
2. Select a character from the roster. You'll see their **Player Name**, **Current Money**, and **Money Offset**, along with the **Band Name** when available.
3. Enter a balance in **New Money** or use one of the buttons below. You can also edit **Player Name**.
4. Switch characters and keep editing. The roster shows your pending balances, while **Current Money** shows the selected character's last saved balance.
5. Click **Save Changes** once to apply all pending edits. The editor verifies the updated data before replacing your save.
6. Transfer the edited save back to your Xbox 360 or RPCS3.
7. **Profit.**

| Button | What it does |
| --- | --- |
| **Max Selected** | Gives the selected character $2,147,483,647. |
| **Max All** | Gives every character in the save $2,147,483,647. |
| **Reset Selected** | Discards the selected character's unsaved name and money changes. Other characters keep their pending edits. |

For a custom balance, enter digits only, from `0` to `2147483647`. The maximum is `0x7FFFFFFF` in hexadecimal.

**Want to max out everyone except one character?** Click **Max All**, select that character, then click **Reset Selected** to restore their saved name and balance before saving.

## Renaming characters

The editor shows how many **UTF-8 bytes** the selected name must use. Keeping the same byte length preserves the position of the data that follows the name in the save.

For example, you can rename `Jill` to `Jack` because both use four bytes. `José` also has four letters, but it uses five UTF-8 bytes. The editor also updates matching band roster entries linked to that character's ID.

## Why is Save Changes disabled?

An asterisk (`*`) marks a character with unsaved changes. A red row marked `!` means the name or balance is invalid. **Save Changes** becomes available when you have at least one pending edit and every row is valid.

If the editor can't verify the expected number of characters, it stops loading that save. Please let me know if this happens with your file.

## Need help?

Find me (**Nemo**) on Discord in **Nemo's Nautilus**, where I provide support for my tools. Please include the following so I can investigate.

- Your platform and a copy of the original save
- The affected character names and their expected balances in the Rock Shop
- What the editor displayed and any error message you received

## Project background

Discord user **Bubbles** found an obscure Rock Band 2 money editor dating back to **2012**. Its author is unknown. I couldn't get it to run, even in compatibility mode, and after decompiling and studying the heavily obfuscated code, I doubt it ever worked as advertised.

I started my own version in **June 2025** as a proof of concept. After spending far too long trying to recreate the original, I finally made progress when I decided to build the editor from scratch.

This project wouldn't have been possible without the DTB decryption code from **StackOverflow0x's Rock Band 3 Save Game Scores Editor**.

As always, I put my own spin on it. Enjoy!
