# Bounded check of the new 0.3.0 interface

The original manual 0.1.2 round is complete; do not repeat it. Nico reports the 0.2.5 plugin works. Only the redesigned interface and newly expanded quantity selection need a client observation. Fixtures are not visual/gameplay certification.

1. Update through the existing combined feed. Open /rtf and the Summoning Bell list, pause competing inventory automation and use Bestände einlesen. Do not manually click menus during the run.
2. In Schätze & Erlös, check that captured items remain visible without prices; unknown values are —. Try the search, checkbox, a small quantity and Alle. No movement occurs until the complete real-transfer preview is explicitly confirmed. Behalten/protected/stale rows must stay visible and respect their limits.
3. For an optional no-movement check, enable Einstellungen → Erweitert → Testfunktionen anzeigen. Select small cheap amounts, choose Entnahme prüfen, inspect owner/item/quality/quantity and use Nur simulieren. It navigates menus but emits no split/move callbacks.
4. If choosing a real transfer, return to the Bell list, inspect a fresh exact preview, pause competing automation and use Pausiert – jetzt entnehmen once. This confirms only that displayed plan. Keep an empty player slot per planned stack and an empty retainer slot for partial quantities. Check the terminal receipts and both inventories; no valuable items or forced rare cases needed.
5. On a mismatch/unknown outcome use STOP and Hilfe → Diagnose → Diagnose exportieren. Do not blindly retry. STOP does not undo completed moves or send cleanup clicks. Report the actual UI/FPS observation; synthetic benchmarks are not FPS evidence. No sales, listings or gil operations.
