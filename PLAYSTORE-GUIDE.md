# Play Store Guide — Rawalpindi Drive 3D (Roman Urdu, step by step)

## Pehle sach samajh lo
- Play Store par live karna free nahi: Google Play Console developer account ki **one-time $25 fee** hai (credit/debit card chahiye, Pakistan se pay ho jati hai).
- Pehli dafa review mein kuch din lag sakte hain. Naye personal accounts par closed testing ki requirement hoti hai (neeche dekho).
- Game offline hai, koi data collect nahi karti, is liye forms asan hain.

## Step 1: Developer account
1. play.google.com/console kholo, apne Google account se sign in karo.
2. Developer account banao, $25 one-time fee pay karo, identity verification complete karo (CNIC/passport manga ja sakta hai).
3. Developer name choose karo, yehi Play Store par dikhega, masalan "Tayyab Ali Games".

## Step 2: App banao
1. Console > Create app.
2. App name: **Rawalpindi Drive 3D**, language English (US), type Game, Free.
3. Declarations accept karo.

## Step 3: Store listing
- **Title:** Rawalpindi Drive 3D
- **Short description (80 chars):** Drive bikes and cars in Rawalpindi, pick passengers, earn rupees!
- **Full description draft:**
  "Rawalpindi Drive 3D is a ride-hailing driving game set on the real roads of Rawalpindi, Pakistan. Drive through Saddar, Raja Bazaar, Murree Road, Satellite Town, Commercial Market, Chaklala, PWD and Bahria Town. Choose from 4 Pakistani bikes and 4 economy cars, accept passenger rides, negotiate fares, and earn virtual rupees to unlock better vehicles. Realistic driving physics, traffic and rickshaws, Pakistani speed breakers, day and night cycle, and easy mobile controls. Map data © OpenStreetMap contributors."
- **Category:** Racing (ya Simulation). Tags: driving, taxi, simulator.
- **Icon:** 512x512 PNG. Unity mein screenshot le kar ya Canva se banao, car/bike + "Rawalpindi Drive" text.
- **Feature graphic:** 1024x500 PNG lazmi hai.
- **Screenshots:** kam az kam 2, behtar 4-8. Apne phone par game chala kar screenshots lo (landscape). Jhooti/edited screenshots mat lagao, rejection ho sakta hai.

## Step 4: Privacy policy
1. `PRIVACY-POLICY-TEMPLATE.md` mein apna naam/email bharo.
2. Free host karo: GitHub Pages (repo banao, file ko index.html bana kar Pages on karo) ya Google Sites.
3. Us page ka URL Console > App content > Privacy policy mein dalo. URL khulna chahiye, login nahi mangna chahiye.

## Step 5: App content forms
- **Data safety:** Game offline hai, koi data collect/share nahi hota. "No data collected" select karo. (Agar baad mein ads/analytics lagao to ye form update karna hoga.)
- **Content rating:** Questionnaire bharo, driving game, koi violence/blood nahi, sab "No". Rating Everyone/3+ ayegi.
- **Target audience:** 13+ ya 18+ select karo (bachon ke liye select karne se extra rules lag jate hain).
- **Ads:** "No ads" (abhi ads nahi hain).
- **Government app:** No. **Financial features:** No (game ke andar virtual rupees hain, real paisa nahi).

## Step 6: Testing (naye accounts ke liye lazmi ho sakta hai)
Google ke naye personal developer accounts ke liye aam tor par **closed testing mein kam az kam 12 testers, 14 din** ki requirement hoti hai production se pehle — **current requirement Console mein check kar lena**, policy badalti rehti hai.
1. Console > Testing > Closed testing > Create track, AAB upload karo.
2. 12 doston/family ke Gmail add karo, unhein opt-in link bhejo, wo install kar ke 14 din rakhein.
3. Phir "Apply for production access" ka option ayega.

## Step 7: Release upload
1. Pehle **Internal testing** mein AAB upload kar ke khud phone par Play Store se install kar ke test karo.
2. Phir Closed testing (Step 6), phir **Production** release banao, AAB upload karo, release notes likho: "First release: Rawalpindi real roads, 4 bikes, 4 cars, passenger rides."
3. Review submit karo. Pehla review aam tor par 1-7 din leta hai.

## Common rejection reasons (bacho)
- Privacy policy URL na khulna ya missing.
- Screenshots game se match na karna.
- Brand names/logos: game mein "Mehran/Cultus/Corolla" jaisay naam fictional-ish rakhe hain, lekin store listing/title mein car brand names mat likho, logo bilkul nahi.
- App crash hona: upload se pehle 2-3 mukhtalif phones par test karo, khaas kar kam RAM wala phone.
- Target API level purana: Unity ka latest LTS use karo, target SDK Auto rakho.
- Data safety form ghalat bharna.

## Update ka tareeqa
1. Code change karo, Player Settings mein Version barhao (1.0 -> 1.1) aur **Bundle Version Code lazmi barhao** (1 -> 2 -> 3).
2. Usi keystore se sign kar ke naya AAB banao.
3. Console > Production > Create new release > AAB upload > review.
Keystore kho gaya to update impossible hai, backup lazmi hai.

## Paisay kamana (baad mein)
Ads (AdMob) ya in-app purchases baad mein lag sakte hain, lekin phir data safety, ads declaration aur privacy policy update karni hogi. Pehle game live kar ke reviews lo.

## Landscape / steering / camera notes (is update ke baad)
- Game **hamesha landscape (horizontal)** chalegi, portrait band hai — Play Store screenshots bhi landscape mein lena (phone par game khol kar).
- Steering ke 3 options hain: on-screen **steering wheel** (drag), **buttons**, **tilt**. Store description mein ye feature likh sakte ho.
- Camera views: **Front** (gari ka detailed front), Chase, Hood, Cockpit — CAM button / C key. Screenshots ke liye Front aur Cockpit view sab se achay lagenge.
- Physics Bus Simulator Indonesia jaisi heavy feel par tuned hai (Unity PhysX). Description mein kisi aur game ka naam mat likhna (copyright/trademark rejection ho sakta hai), sirf "realistic driving physics" likho.
