# Coffee Shop Business Simulator

Run your own coffee shop: choose an interior, buy software, hire a team and watch the money come in. The business keeps running while the game is closed; when you open it again, all the time that passed is calculated.

- Website and downloads: https://coffee-shop.webart.work
- Releases: https://github.com/WebArtWork/coffee-shop.webart.work/releases
- The business it is based on: https://edudb.webart.work/business/coffee-shop

Single player, for Windows and Android. Built with Unity 6000.7 on the [IT Kamianets 3D Engine](https://3d.itkamianets.com).

## How it plays

1. Choose an interior: Cozy Corner, City Loft or Green Garden.
2. Buy the till system. Nobody can pay without it.
3. Open the door. You work alone at first: at the till and at the coffee machine.
4. Hire people when the queue gets long. The roles, their duties and the subjects they learn come from EduDB: barista, cashier, manager, pastry cook, purchasing manager, accountant, marketing specialist and cleaner.
5. Buy more software: stock control, accounting, shift planner, loyalty cards and online orders.
6. Work in the shop yourself: press Work, choose any of the eight roles and do its job in first person.
7. Close the game. The shop goes on without you, with the same rules as when you watch.

A new player is not alone. The person you hired for the role (or a trainer) shows the first task, then tells you what to do, then only checks. After ten good lattes you make a latte by heart: no colleague, no markers, no list. Every drink and dessert is learned by itself.

| Role | What you do | What it brings |
| --- | --- | --- |
| Barista | Take a cup, grind, pull, steam and hand over | The sale and a tip |
| Cashier | Enter the order, add it up, take the card or give change | The sale and a tip |
| Manager | Listen to a guest or a colleague, answer, fix the problem | Rating |
| Pastry cook | Follow the recipe, mix, bake, fill the display | Fresh desserts, more dessert sales |
| Purchasing manager | Count the stock, choose the best offer | Cheaper ingredients for a while |
| Accountant | Take the papers, sort them, work out the profit | Fewer fines for a while |
| Marketing specialist | Photograph the shop, write and publish a post | More guests for a while |
| Cleaner | Choose a safe product, mop, wipe a table | A cleaner shop |

One real second is one minute in the shop. A business day lasts 12 and a half real minutes. Closing the shop (not the game) stops the clock.

**Controls:** drag or W A S D to move, mouse wheel or pinch to zoom, Esc for the menu. In a role: W A S D and the mouse to walk and look, E or the left button to work (hold it to mix and mop), Esc for a break. On a phone: the stick, a drag to look, and the button.

## Open the project

Unity **6000.7.1f1** with Android Build Support for the APK. Open the folder in Unity Hub, then open `Assets/Scenes/Main.unity` and press Play. The scene is made by code: `Coffee Shop > Build Scene`.

Rules, structure and the release steps are in [AGENTS.md](AGENTS.md).
