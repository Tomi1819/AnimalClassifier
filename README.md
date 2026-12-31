# AnimalClassifier 🐾

**AnimalClassifier** is a machine learning-powered web application designed to recognize animals from uploaded images and videos. Built with .NET 10 and ML.NET, it offers a secure, scalable, and developer-friendly API for classification tasks.

## 🔍 Overview

This application enables users to upload images of animals and receive classification results powered by a trained machine learning model. It includes user authentication, image history tracking, and a RESTful API for seamless integration with external applications.

## 🧠 Features

- ✅ Upload images and receive AI-based classification
- 🔐 Secure user authentication and registration using JWT
- 🗝️ Passkey sign-in, alongside the password
- 🔑 Password reset over email
- 🔄 Password changes for a signed-in user
- 🚪 Signing out of every other device
- ✏️ Changing the name an account goes by
- 📦 Exporting an account's data, uploads included
- 🗑️ Deleting an account, along with everything it uploaded
- 🕓 History tracking of recognized images
- 🏆 A collection of every animal the model knows, filled in as each is found
- 🎖️ Levels and badges, earned by finding animals and helping the model learn
- 💬 Feedback on each image's recognition, reviewed and exported to retrain the model
- 🔗 RESTful API for integration with other applications

## 🛠️ Technologies Used

- **Backend**: .NET 10, ASP.NET Core Web API
- **Machine Learning**: ML.NET
- **Database**: Entity Framework Core
- **Authentication**: ASP.NET Identity, JWT
- **Frontend**: [AnimalClassifier.Frontend](https://github.com/Tomi1819/AnimalClassifier.Frontend)

## 🚀 Getting Started

### Prerequisites

- Windows or Linux, 64-bit
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [SQL Server](https://www.microsoft.com/en-us/sql-server/sql-server-downloads) or another supported database

OpenCV, which decodes every uploaded image and video, is referenced by its
runtimes for those two platforms, in `AnimalClassifier.Infrastructure`, the one
project that uses it. On Linux that runtime needs GTK 3, which a desktop has but
a server or a container may not (`apt-get install libgtk-3-0`). The tests need a
SQL Server of their own on Linux; see [Running the tests](#running-the-tests).

`global.json` pins the SDK to 10.0.405, or a later patch of it. A newer SDK
brings newer analyzers, and as every warning fails the build, moving to one is
a change of its own rather than whatever a machine happens to have installed.

### First administrator

Register an account, confirm its email with the link mailed to it, set the email as `Admin:Email`, and restart the backend. On startup that account is made an administrator; sign in again for the role to take effect.

```bash
cd AnimalClassifier
dotnet user-secrets set "Admin:Email" "you@example.com"
```

The setting acts only while there is no administrator, and only on a confirmed
email. Whoever registers the address before its owner is not given the role,
and an administrator whose role another revoked does not get it back on the
next start. Removing the setting demotes no one.

### Registering and confirming the email

`POST /api/auth/register` takes `{ fullName, email, password }`, and answers
`201 Created` with the account as `GET /api/account` shows it, which is where
its `Location` header points. The email has to be one, of at most 256
characters. Nobody is signed in by it. The account is then emailed a link to
the frontend's `Frontend:ConfirmEmailPath` page, carrying the address and a
token, which the page sends to `POST /api/auth/confirm-email` as
`{ email, token }`. It lasts a day, where a password reset link lasts an hour,
since it lets no one in and nobody is waiting on it.

Signing in does not wait for the confirmation. What does is anything that
trusts the address, such as `Admin:Email`. `GET /api/account` says whether the
email is confirmed, and `POST /api/account/resend-confirmation-email` mails a
signed-in user another link. If the mail server fails it, the answer is
`503 Service Unavailable`, where at registration the failure is only logged,
since the account is there either way.

Resetting a forgotten password confirms the email too, since its link was
mailed to the address as well and shows the same thing.

Each registration mails an address its caller picks, so one address may
register only so many accounts, and one account may ask for only so many
links. Using a link is limited per address too. Beyond any of these, the answer
is `429 Too Many Requests`.

| Setting | Meaning |
| ------- | ------- |
| `Frontend:ConfirmEmailPath` | The page that receives the token, which has to match the frontend. |
| `RateLimiting:RegisterPermitLimit`, `RateLimiting:RegisterWindowMinutes` | How many accounts one address may register per window, 10 an hour unless set. |
| `RateLimiting:ConfirmationEmailPermitLimit`, `RateLimiting:ConfirmationEmailWindowMinutes` | How many links one account may ask for per window, 3 every 15 minutes unless set. |
| `RateLimiting:ConfirmEmailPermitLimit`, `RateLimiting:ConfirmEmailWindowMinutes` | How many times one address may use a link per window, 10 every 15 minutes unless set. |

### Sign-in attempts

Five wrong passwords in a row lock an account for five minutes, which is
Identity's default. That guards the account they were tried on, but not against
one address trying a few passwords on every account, or locking the same
account again and again. `POST /api/auth/login` is therefore limited per
address as well, and answers `429 Too Many Requests` beyond the limit. Signing
in with a passkey has nothing to guess, but checking one is work anyone can ask
for, so it has a limit of its own.

| Setting | Meaning |
| ------- | ------- |
| `RateLimiting:LoginPermitLimit`, `RateLimiting:LoginWindowMinutes` | How many sign-in attempts one address may make per window, 10 every 15 minutes unless set. |
| `RateLimiting:PasskeyLoginPermitLimit`, `RateLimiting:PasskeyLoginWindowMinutes` | How many requests one address may make per window to sign in with a passkey, which takes two, 20 every 15 minutes unless set. |

The address is the one the connection comes from. Behind a reverse proxy that
is the proxy's, which would have every caller share one allowance, so the
caller's own is taken from the `X-Forwarded-For` header the proxy adds. Only a
proxy on this machine, or one named in `ForwardedHeaders:KnownProxies`, is
believed; see [Deploying](#deploying). An IPv6 caller usually has a whole `/64`
network of addresses to pick from, so the network is counted as one address. The
same goes for every other limit kept per address.

The limit slows an address down rather than stopping it: one address can still
lock an account for part of each window, and many addresses are not slowed at
all. A lockout only stops signing in, though. A session that is already open
carries on, and its owner can still change the password, add a passkey or
delete the account.

### Confirming the password

Changing the password, adding a passkey and deleting the account each ask a
signed-in user for their password. One account's password may be checked only
so often across all three, right or wrong, so an unattended session cannot be
used to guess it. Beyond that the answer is a bad request saying so, until the
window ends.

| Setting | Meaning |
| ------- | ------- |
| `RateLimiting:PasswordConfirmationPermitLimit`, `RateLimiting:PasswordConfirmationWindowMinutes` | How many times one account's password may be checked per window, 10 every 15 minutes unless set. |

This is kept apart from the lockout on signing in, in both directions. Anyone
can lock an account out by getting its password wrong, and that must not keep
its owner from changing it. A wrong guess made inside a session, in turn, must
not keep the owner from signing in.

### Passkeys

A passkey signs a user in with their device instead of their password. Passwords
stay, because an account whose only passkey was on a lost phone would otherwise
have no way back in, and the reset email remains that way back.

A passkey is bound to the domain the browser shows the user, which is the
frontend's rather than this API's. The relying party id is therefore taken from
the host in `Frontend:BaseUrl`, and `Passkey:ServerDomain` overrides it.

| Setting | Meaning |
| ------- | ------- |
| `Passkey:ServerDomain` | The domain passkeys are bound to. Left empty, the host from `Frontend:BaseUrl`, which is right whenever the frontend is served from one domain. |

The two have to sit under one domain. A frontend on `app.example.com` and an API
on `api.example.com` share `example.com`, which is then the setting; unrelated
domains share nothing, and passkeys cannot be used at all. Credentials do not
carry across, so one registered against a development domain will not work
against a deployed one.

Browsers only offer passkeys in a secure context. `localhost` counts as one, so
development needs nothing; everywhere else means HTTPS.

Adding a passkey asks for the account's password. `POST /api/passkeys/options`
takes `{ password }`, and the state it answers with is what `POST /api/passkeys`
needs to register the passkey, answered `201 Created`. `GET /api/passkeys` lists
the account's passkeys, and `DELETE /api/passkeys/{id}` removes one. A passkey outlasts the session that adds it, and
a password change leaves it in place, so a session alone is not enough to add
one. The password can be checked only so often, as described under
[Confirming the password](#confirming-the-password).

The schema keeps passkeys from version 3 onwards, which the `AddPasskeys`
migration moves to. An existing database needs it applied:

```bash
dotnet ef database update -p AnimalClassifier.Infrastructure -s AnimalClassifier
```

It also narrows `AspNetUsers.PhoneNumber` to 256 characters, a column nothing
here writes to.

### The profile and the name

`GET /api/account` answers with the account as
`{ id, fullName, email, emailConfirmed, dateRegistered }`. The token carries
only the email, so this is where a client reads the rest.

`PUT /api/account/name` takes `{ fullName }` and answers with the profile as it
now stands. The name is kept as typed apart from its spacing, so a name such as
"McDonald" can be put right; registration still capitalises each word. A blank
name, or one over 100 characters, is a bad request. Registration refuses a name
over 100 characters as well, so an account can always save the name it has.
Sessions carry on, since the name plays no part in signing in.

Every date the API sends is UTC and ends in `Z`, including the registration
date here.

Passkeys registered before the change keep the old name on the user's device,
where it was stored when they were created.

### Changing a password

`PUT /api/account/password` takes the current password and the new one.
The current password can be checked only so often, so an unattended session
cannot be used to guess it; see
[Confirming the password](#confirming-the-password).

A password has to be at least 8 characters long and cannot be the account's
email, wherever it is set: registration and a password reset hold to the same
rules. Length is the only rule about what it contains. Changing a password to
the one the account already has is refused too. An account whose password was
set before the minimum was raised keeps signing in with it.

The change ends every session the account had open, the caller's included, so
the answer carries a new token in the same shape as a sign-in. A client that
keeps it stays signed in; everywhere else has to sign in again.

### Signing out other devices

`POST /api/account/sign-out-other-sessions` changes the account's security
stamp, which every request's token is checked against, so every session ends on
its next request. That covers tokens a user cannot reach any other way, such as
one copied off a lost device; signing out in a browser only forgets its own
copy. As with a password change, the answer carries a new token so the caller
stays signed in. Unlike one, it asks for no password, so that token runs out
when the caller's old one would have. With a full lifetime, a token could be
kept alive for good by trading it in before it expired.

Passkeys are left alone, since they are ways in rather than sessions. Password
reset links still waiting to be used stop working, because Identity ties them to
the stamp too.

### Exporting an account's data

`GET /api/account/export` answers with a ZIP archive of everything the account
holds, named after the day it was made, such as
`animal-classifier-data-2026-09-30.zip`:

| Entry | Contents |
| ----- | -------- |
| `account.json` | The name, email and registration date, and each passkey's name and the date it was added |
| `recognitions.json` | Every recognition, most recent first, with the animal, score, date, frames for a video, the file it was made from, any feedback given on it, where the animal was found, if that is known, and the user's note, if they wrote one |
| `uploads/` | The images as they were stored, and the videos as they were uploaded |

Recognitions cleared from the history are included with `isCleared` set, since
the statistics still count them. What only serves signing in, such as the
password hash and the passkeys' credentials, is left out.

The archive is built in a temporary file rather than in memory, as uploaded
videos can make it large, and the file is deleted once it has been sent. Each
export reads every file the account uploaded, so one account may make only a
few in a while; beyond that it is answered `429 Too Many Requests`.

| Setting | Meaning |
| ------- | ------- |
| `RateLimiting:DataExportPermitLimit`, `RateLimiting:DataExportWindowMinutes` | How many exports one account may make per window, 3 every 15 minutes unless set. |

### Deleting an account

`DELETE /api/account` takes the account's password, which can be checked only
so often like any other confirmation of it, and answers `204 No Content`. The account
goes at once, with nothing to undo, and every session goes with it.

Its recognitions are removed, cleared ones included; the feedback given on
them, its uploaded files and its passkeys go as well.
The admin audit log keeps its entries, showing `Deleted user` where the account
was named, so the log still covers everything that was done.

An administrator cannot delete their account, which keeps someone able to
manage the site. Another administrator has to revoke the role first.

Leaving an entry's account empty needs the `AllowDeletedAccountsInAuditLog`
migration. An existing database needs it applied, with the same
`dotnet ef database update` as above.

### Security alerts

The account's owner is emailed whenever its password is changed or reset, a
passkey is added or removed, or its other devices are signed out, so that
someone else doing it does not go unnoticed. Each email says what happened and
how to take the account back if it was not them. None of them carries a link,
so a genuine alert never looks like the phishing it warns about.

An alert goes out once the change has been made. A mail server that fails to
send it is logged rather than reported, since an error would tell the user that
a change which went through had not. The alerts use the same email settings as
password resets, below.

### Password reset emails

The messages go out over SMTP wherever one is configured. Development may leave it unconfigured, and then writes them to the log instead, so the link is in the console and no mail server is needed. Everywhere else the app refuses to start until `Email:Host` and `Email:SenderEmail` are set.

| Setting | Meaning |
| ------- | ------- |
| `Email:Host`, `Email:Port` | The SMTP server. Port 465 is treated as implicit TLS, and any other port has to upgrade with STARTTLS, so a server that cannot is refused rather than sent the credentials and links in the clear. A server on this machine, such as a mail catcher, may go without. |
| `Email:UserName`, `Email:Password` | Credentials, left empty for a server that wants none. `compose.yaml` takes them from `EMAIL_USERNAME` and `EMAIL_PASSWORD` in `.env`. |
| `Email:SenderEmail`, `Email:SenderName` | Who the messages come from. Providers deliver reliably only for a domain they have been given permission to send for. |
| `Frontend:BaseUrl` | Where the frontend is served from. The emailed links are built from this rather than from the request, whose host header is chosen by its caller. |
| `Frontend:ResetPasswordPath` | The page that receives the token, which has to match the frontend. |
| `RateLimiting:PasswordResetPermitLimit`, `RateLimiting:PasswordResetWindowMinutes` | How often one address may ask for a reset. |

The password is a secret, so it belongs in an environment variable rather than in `appsettings.json`:

```bash
export Email__Password="..."
```

To watch the real messages while developing, run a local mail catcher such as [Mailpit](https://mailpit.axllent.org/) or [smtp4dev](https://github.com/rnwood/smtp4dev), which accept everything and deliver nothing, and point the app at it. The settings go in user secrets, so that a clone without them still runs:

```bash
cd AnimalClassifier
dotnet user-secrets set "Email:Host" "localhost"
dotnet user-secrets set "Email:Port" "1025"
dotnet user-secrets set "Email:SenderEmail" "no-reply@animalclassifier.test"
```

Removing them again, with `dotnet user-secrets remove "Email:Host"`, puts the links back in the log.

A link stays valid for an hour, is spent once it is used, and changing a password ends every session that account had open.

### Uploading images and videos

`POST /api/recognitions/images` takes a JPEG, PNG, WebP or GIF image, and
`POST /api/recognitions/videos` an MP4, MOV or AVI video, each in the `file`
field and of at most 5 MB. A file's name and content type are whatever its sender
says they are, so its first bytes are checked as well, and a file that is not
really one is refused before anything reads it.

An image is then decoded and encoded afresh as a JPEG, whatever it came as,
which is what is classified, stored and shown. Only the pixels make it across:
what the camera wrote beside them, such as where the photo was taken, is left
behind, and the rotation it recorded is made to the pixels instead. An
animated GIF or WebP keeps only its first frame. Images uploaded before every
one was stored as a JPEG keep the format they came in.

Decoding takes the memory of every pixel the image's header claims, so one of
more than 50 megapixels is refused before it is decoded, and a video whose
frames are larger than 4K before any frame is read.

A video is classified a frame at a time, one frame for every second of it. A
video long enough to give more than 120 frames is sampled further apart, so
that how long it takes has a bound however long the video is, and one that
cannot be read is refused. An animal counts only when the model scores it at
0.6 or more in at least three frames, since a single frame is often a blur or a
glimpse; a video in which none does is recorded as `Unknown`.

An upload that fails at any step leaves nothing behind: no file, and no
recognition in the history.

An upload is answered `201 Created`, with a `Location` header pointing to the
recognition it made, and the recognition as every answer shows one:

```json
{ "id": 42, "mediaPath": "/api/media/...", "isVideo": false, "recognizedAnimal": "fox", "predictionScore": 0.93, "framesProcessed": null, "dateRecognized": "2026-12-11T09:15:00Z", "feedback": null, "place": null, "note": null }
```

A score is a number from 0 to 1. A video's `recognizedAnimal` is the animal
seen in it most clearly, or `Unknown`, with its average score, and its answer
adds `topAnimals`, each `{ animalName, averageScore }`, strongest first, which
only its upload tells, as they are not kept. `GET /api/recognitions/{id}` answers any
of the signed-in user's recognitions the same way, cleared or not.

A request more than a megabyte larger than the largest file is cut off unread
and answered `413 Payload Too Large`; one just over the limit is still read, so
that it can be told how large a file may be. One account may upload only so
many files a while, and is answered `429 Too Many Requests` beyond that.

Decoding and classifying take a processor for as long as they last, and a video
for a run per frame, so only so many uploads are worked on at once, whoever
sends them. The rest wait their turn, and once too many are waiting, an upload
is answered `503 Service Unavailable` at once rather than kept waiting. A caller
who goes away gives up their turn, and a video stops between frames, as nothing
has been recorded by then.

| Setting | Meaning |
| ------- | ------- |
| `RateLimiting:UploadPermitLimit`, `RateLimiting:UploadWindowMinutes` | How many files one account may upload per window, 20 every 15 minutes unless set. |
| `RateLimiting:ConcurrentClassificationLimit` | How many uploads are worked on at once, one for each processor unless set. |
| `RateLimiting:ClassificationQueueLimit` | How many more may wait for a turn, 20 unless set. |

### Loading uploaded images and videos

Nothing serves the upload folder. Every answer that shows an upload, such as
an upload's own, the history and the search, links to it as
`/api/media/{token}`, relative to the API, and only that link loads it. A
browser loads it from an image or a video tag, which sends no token, so the
link itself is what grants it, without signing in. It is encrypted and
signed, so neither the user nor the file can be read from it and no other link
can be made from it. It works for an hour, and stops at once when its file is
deleted, along with the account. A page is answered with fresh links each time
it asks, so the hour only has to outlast the page being looked at.

The browser may keep a file for as long as its link works, but nothing between
the two may, and a video is answered in ranges, so it can be played from any
point.

Clearing the history keeps the recognitions, which the statistics still count,
but takes them out of the history and the search, so no new link is made to
them. Their files stay, private, in the owner's copy of their data. Where each
animal was found and what the user noted are forgotten, which cannot be undone,
as nothing but the user ever read them.

`DELETE /api/recognitions/{id}` deletes one of the signed-in user's
recognitions for good, image or video, cleared or not, and answers
`204 No Content`. Its file and any feedback on it go with it, so the
statistics, the collection, the achievements and the training export no longer
count it. Another user's is answered `404 Not Found`, as one that does not
exist is.

### History and search

`GET /api/history?page=1` answers one page of the signed-in user's
recognitions, most recent first, 20 to a page, as
`{ items, page, pageSize, totalCount }`, each a recognition as an upload's
answer shows it. The page counts from 1, and is the
first unless given; one past the last has no items. An administrator reads any
user's the same way, from `GET /api/admin/users/{id}/history?page=1`, but for
the places and the notes, which are left out; see
[Where an animal was found](#where-an-animal-was-found) and
[Notes on a recognition](#notes-on-a-recognition).
`DELETE /api/history` clears the signed-in user's history, as described under
[Loading uploaded images and videos](#loading-uploaded-images-and-videos), and
answers `204 No Content`.

`GET /api/history/search?term=cat` finds the animals whose name contains
the term among the signed-in user's own images, and answers each as
`{ animalName, count, images }`: how many of them it was recognised in, and
the 12 most recent, each a recognition as an upload's answer shows it, so that
a page can open one with its feedback. No other user's images are ever found. A term such as `a` matches nearly every animal, so one
recognised less than 70% as often as the match recognised most is left out. The
animal the term names in full is always shown, and first, as `cat` would
otherwise be hidden by enough images of a `caterpillar`.
Videos are left out, as the page shows images, and so are recognitions cleared
from the history. When nothing
matches, the answer is `404 Not Found`.

### Statistics

The statistics are the signed-in user's own, read from every recognition they
made, cleared ones included, since clearing the history does not undo a
recognition. No other user's recognitions change them.

| Endpoint | Answers |
| -------- | ------- |
| `GET /api/statistics/total` | How many recognitions the user has made, as a number. |
| `GET /api/statistics/top-animals` | The 3 animals they recognised most, most first, as `[{ animalName, count, hasImages }]`. |
| `GET /api/statistics/activity?days=30&timeZone=Europe/Sofia` | How many they made on each of the last days, up to and including today, as `[{ date, count }]`, oldest first. |

A video nothing was recognised in counts towards the total, but is no animal, so
it is never among the top ones. An animal has images when a search for it would
find any: one seen only in videos, or only in recognitions since cleared, has
none.

A day of the activity starts and ends as it does in the time zone, which is
UTC unless given; one the server does not know is answered
`400 Bad Request`. The days are 30 unless given, and at most 365.

### Collection

`GET /api/collection` answers every animal the model knows, in alphabetical
order, as a collection the signed-in user fills in by finding them:

```json
{
  "knownCount": 90,
  "foundCount": 23,
  "animals": [
    { "animalName": "antelope", "count": 0, "dateFirstRecognized": null, "bestImage": null },
    { "animalName": "badger", "count": 4, "dateFirstRecognized": "2026-10-02T09:15:00Z", "bestImage": { "id": 42, "mediaPath": "/api/media/...", ... } }
  ]
}
```

A recognition finds an animal when the model was sure enough of it, or when
the user says it shows that animal:

| What the user said of it | What it finds |
| ------------------------ | ------------- |
| Nothing | The animal the model named, when it scored it at `Collection:MinimumScore` or more, and nothing below that |
| That the model was right | The animal the model named, however low its score |
| That it is another animal the model knows | That other animal, and not the one the model named |
| That it is an animal the model does not know | Nothing |

So an animal the model was unsure of joins the collection once the user says
the model was right, and a mistake the user corrects counts for the animal
they named. The rule is applied as the collection is read, so a recognition
made before it, or feedback changed since, counts as the rule says now. An
administrator's review of the feedback does not change it: the review is of
what goes into training, and the collection is the user's own.

An animal stays found when the history is cleared, as the statistics count it,
and a video finds one as an image does, though only an image can be told the
model was right. Its `count` and `dateFirstRecognized` are read from all of the
user's recognitions that found it, and are none and null while it is not
found. No other user's recognitions change it.

Its `bestImage` is the recognition of the image that shows it best, as an
upload's answer shows one, so that a page can open it with its feedback. It is
picked among those still in the history that found it: one the user said shows
it comes before one only the model was sure of, then the one the model was
surest of, and of those equally sure, the most recent. It is null when there is
none: for an animal not found yet, or found only in videos or in images since
cleared.

The animals are read from the model, as the feedback's are, so a model trained
on more has more to find. A recognition of an animal the model does not know,
such as a video's `Unknown`, is no part of the collection.

`GET /api/recognitions/{id}/find` answers what one of the user's
recognitions did for their collection, which the dashboard shows once an upload
is recognised, and again once the user says whether the model was right:

```json
{ "status": "FirstFind", "animalName": "badger", "foundCount": 24, "knownCount": 90 }
```

| `status` | Meaning |
| -------- | ------- |
| `FirstFind` | It is the first of the user's recognitions to find `animalName`. |
| `AlreadyFound` | An earlier recognition found `animalName`, or, for one the model was not sure enough of, any other did. |
| `Unconfirmed` | The model was not sure enough of `animalName`, which the user has not found otherwise. Saying the model was right finds it. |
| `None` | It finds no animal the model knows, and `animalName` is null. |

A recognition that does not exist, or is another user's, is answered
`404 Not Found`, as the two are not told apart.

| Setting | Meaning |
| ------- | ------- |
| `Collection:MinimumScore` | The least score at which the model's word is taken for an animal, from 0 to 1, and 0.5 unless set: where the dashboard starts calling the model not confident. |

### Achievements

`GET /api/achievements?timeZone=Europe/Sofia` answers the signed-in user's
level, and every badge with how far they are towards it:

```json
{
  "foundCount": 23,
  "knownCount": 90,
  "level": { "number": 4, "name": "Tracker", "animalsNeeded": 20, "isReached": true },
  "nextLevel": { "number": 5, "name": "Ranger", "animalsNeeded": 35, "isReached": false },
  "levels": [ ... ],
  "badges": [
    { "id": "teacher", "name": "Teacher", "description": "Tell us whether the model was right 10 times.", "goal": 10, "progress": 4, "isEarned": false, "dateEarned": null }
  ]
}
```

The levels count the animals found, as the collection counts them, so a level
is reached when the last animal it needs is first found:

| Level | Animals found |
| ----- | ------------- |
| Newcomer | 0 |
| Spotter | 3 |
| Explorer | 10 |
| Tracker | 20 |
| Ranger | 35 |
| Naturalist | 50 |
| Zoologist | 70 |
| Master of the Wild | Every animal the model knows |

A level that would need as many animals as the model knows, or more, is left
out, so a model that knows fewer animals has fewer levels.

| Badge | Earned by |
| ----- | --------- |
| `first-find` | Finding an animal |
| `sharp-eye` | A find of the animal the model named, which it scored at 0.95 or more |
| `film-maker` | Finding an animal in a video |
| `teacher` | Feedback on 10 recognitions |
| `corrector` | Naming another animal the model knows, 5 times |
| `discoverer` | Naming an animal the model does not know |
| `helping-hand` | Feedback shared for training, and accepted by an administrator |
| `on-a-roll` | Recognitions on 7 days in a row, whether or not they find an animal |

The days in a row are counted in the time zone, which is UTC unless given; one
the server does not know is answered `400 Bad Request`. The progress towards
them is the longest run so far, which does not depend on what day it is.

Nothing of it is stored. It is worked out from the user's recognitions each
time it is read, cleared ones and videos included, so recognitions made before
the achievements existed count too, and a badge's `dateEarned` is when its goal
was reached, as the recognitions and their feedback date it. No other user's
recognitions change it.

So an achievement can also be lost: when a recognition it needs is deleted,
when feedback it needs is changed or withdrawn (which for `helping-hand` means
until an administrator accepts it again), when the days in a row are counted in
another time zone, or when a model that knows other animals changes how many
are found or needed. To keep them for good, they would have to be stored, and
before such a model is put in place, as those already lost cannot all be worked
out afterwards.

`GET /api/recognitions/{id}/achievements?timeZone=Europe/Sofia` answers what
one of the user's recognitions earned them, which the dashboard shows with each
result, new or from the history, and again once the user says whether the model
was right:

```json
{ "newLevel": { "number": 2, "name": "Spotter", ... }, "newBadges": [ { "id": "first-find", ... } ] }
```

Each level and badge is earned by one recognition alone: a level by the one
that first found the last animal it needs, and a badge by the one that reached
its goal. Others that counted towards it did not earn it, so `newLevel` is null
and `newBadges` empty for most. A find counts from when its recognition was
made, as the collection dates it, rather than from when it was confirmed, so
confirming an old one can leave the level with a newer one. Feedback counts
from when it was last given, and training from when it was accepted. A
recognition that does not exist, or is another user's, is answered
`404 Not Found`, as the two are not told apart.

### Feedback on a recognition

A user can say of each image's recognition whether the model named the right
animal. `PUT /api/recognitions/{id}/feedback` takes:

```json
{ "verdict": "WrongAnimal", "actualAnimal": "coyote", "comment": "", "allowsTraining": true }
```

| Verdict | Means | `actualAnimal` |
| ------- | ----- | -------------- |
| `Correct` | The model was right. | Left out. |
| `WrongAnimal` | The image shows another animal the model knows. | One of `GET /api/animals`, in any case; it is kept as the model writes it. |
| `UnlistedAnimal` | The image shows an animal the model does not know. | Any other, in letters, with spaces, hyphens or apostrophes between them, of at most 50 characters; it is kept in lower case. |

A comment is optional, of at most 500 characters. The answer is the feedback as
it is kept. A recognition has one feedback at most, so giving it again replaces
it, and `DELETE /api/recognitions/{id}/feedback` withdraws it. `GET /api/feedback`
lists one page of the recognitions the user has given feedback on, each with
its feedback, most recently given first, and each history entry carries its
feedback as well.

Only an image's recognition takes feedback. A video's names only the animal
seen in it most, so it cannot say which frames were wrong, and has no image of
its own to train on.

The animals the model knows are read from the model itself, so a model trained
on more animals offers them without a change here.

Feedback is used to train the model only if `allowsTraining` says so, and only
once an administrator has accepted it. Without it, the feedback still counts
towards what administrators are told of the model's mistakes, which names no
one. Changing a feedback has it reviewed again, and withdrawing it, or deleting
the account, keeps it out of every export after. A model already trained on it
keeps what it learnt, as there is no taking that back.

Clearing the history leaves the feedback where it is, so that it can still be
withdrawn, and the account's copy of its data includes it.

### Where an animal was found

A user can say where they found the animal of any of their recognitions, image
or video. `PUT /api/recognitions/{id}/place` takes a position in degrees, as GPS
and the maps give it:

```json
{ "latitude": 42.6977, "longitude": 23.3219 }
```

The answer is the place as it is kept, rounded to six decimals, about ten
centimetres. A recognition has one place at most, so setting it again replaces
it, and `DELETE /api/recognitions/{id}/place` forgets it, whether or not there
was one. A latitude beyond 90 or a longitude beyond 180 either way is refused,
and so is exactly 0, 0, which is what a device writes when it does not know
where it is. `Place.TryCreate` holds that rule.

Every answer that shows a user their recognition has its `place`, which is null
until one is set. It can show where they live, so nobody else is told it: an
administrator reading the user's history gets no places, and neither the
feedback they review nor the training export names any. The place goes with its
recognition when that is deleted, is forgotten when the history is cleared, and
is in the account's copy of its data.

### Notes on a recognition

A user can write a note about any of their recognitions, image or video, for
themselves. `PUT /api/recognitions/{id}/note` takes it:

```json
{ "note": "Sofia Zoo, with the kids." }
```

The answer is the note as it is kept, in the same shape, without the space
around it. It can be at most 500 characters, on as many lines as the user likes,
and one with nothing in it is refused. A recognition has one note at most, so
writing it again replaces it, and `DELETE /api/recognitions/{id}/note` forgets
it, whether or not there was one.

Every answer that shows a user their recognition has its `note`, which is null
until one is written. As with the place, nobody else is told it, neither an
administrator reading the user's history nor one reviewing their feedback, and
the training export leaves it out. What a user means an administrator to read is
the comment on their feedback instead. The note goes with its recognition when
that is deleted, is forgotten when the history is cleared, and is in the
account's copy of its data.

It is kept exactly as written and may hold anything, markup included, so whoever
shows it has to show it as text.

### Reviewing feedback and retraining the model

An administrator reviews the feedback users allowed training on, under
`/api/admin/feedback`, since a user can be as mistaken about an animal as the
model:

| Endpoint | Does |
| -------- | ---- |
| `GET /api/admin/feedback?status=Pending&page=1` | One page of the feedback in one state of review, `Pending`, `Accepted` or `Rejected`, in the order it was given. Each has its image, what the model said and how sure it was, and the animal it would be trained as, but not whose it is. |
| `POST /api/admin/feedback/{id}/accept`, `.../reject` | Decides one, whatever was decided before. |
| `GET /api/admin/feedback/summary` | How often users agree with the model, the animals it takes for others most often, and the animals it does not know that users named most, counting every feedback. |
| `GET /api/admin/feedback/export` | A ZIP archive of the accepted images, named after the day it was made, such as `animal-classifier-training-2026-10-04.zip`. |

The export reads every accepted image, so it is limited like an account's own
export, by `RateLimiting:DataExportPermitLimit`. It holds:

| Entry | Contents |
| ----- | -------- |
| `dataset/<animal>/<id>.jpg` | An image of an animal the model knows, in a folder named after it |
| `unlisted/<animal>/<id>.jpg` | An image of one it does not |
| `manifest.csv` | Each image's animal, what the model took it for and how sure it was, and what its user said |

The model is not trained here: training takes a processor for many minutes,
and a new model should be checked before it replaces the old one. To retrain
it:

1. Copy the folder the model was trained from, which `MLModel.mbconfig` names,
   and merge the export's `dataset/` into the copy. Each image goes into the
   folder of its animal.
2. Leave `unlisted/` out until an animal has enough images to be learnt, a few
   dozen at least, and then add its folder as a new animal.
3. Open `MLModel.mbconfig` in Visual Studio's Model Builder, point it at the
   copy, and train.
4. Compare the new model with the old on the same images, ones neither was
   trained on, such as a set of exported images kept back for it. Model
   Builder's own score is measured on a part of the folder it picks at random,
   so two of its scores do not compare.
5. Replace `MLModel.mlnet` with the new model, and restart the app, which loads
   it once as it starts.

The accepted feedback stays accepted, so each export holds all of it, and each
model is trained on the original folder and every accepted image together.

### The API's shape

Every route is under `/api`, named after what it serves, in the plural where
there are many: `/api/recognitions/{id}`, `/api/history`, `/api/passkeys`. What
belongs to one recognition hangs off it, such as
`/api/recognitions/{id}/feedback`. A few routes are actions rather than things,
such as `POST /api/auth/login` and `POST /api/account/sign-out-other-sessions`,
and are named for what they do.

- Every route asks for a session, except the ones under `/api/auth`, the media
  links and `/api/health`. A new controller does too, unless it is marked
  `[AllowAnonymous]`, and `EndpointAccessTests` lists every route that is.
- A request that makes something is answered `201 Created`, and a delete
  `204 No Content`, with nothing in the body.
- A recognition is answered in one shape wherever it appears: an upload's
  answer, the history, the search, the collection, the feedback list and an
  administrator's view of a user's history, which alone leaves `place` and
  `note` out.
- A thing's own id is `id`. An animal is `animalName`, except where two are
  told apart, as `recognizedAnimal` and `actualAnimal` are.
- A score is a number from 0 to 1, and a date is UTC, ending in `Z`.

In Development the app describes every route, and what each takes and
answers, as an OpenAPI document at `/openapi/v1.json`. It is not served
anywhere else.

### Errors

Every failure is answered with a message for the user, in one shape:

```json
{ "message": "Only JPEG, PNG, WebP and GIF images can be uploaded." }
```

| Status | When |
| ------ | ---- |
| `400 Bad Request` | The request was understood and refused, such as a wrong password or an unsupported file, or it could not be read, such as a number out of range. |
| `401 Unauthorized` | Signing in failed, or the request's token is missing or no longer valid. |
| `403 Forbidden` | The account lacks the role the request needs, such as an administrator's. |
| `404 Not Found` | What the request names does not exist, or is not the caller's to see, or the API serves nothing at its address. |
| `405 Method Not Allowed` | The address does not take the request's method. |
| `413 Payload Too Large` | The request was larger than the endpoint reads, and was cut off unread. |
| `415 Unsupported Media Type` | The request's body is of a type the endpoint does not read. |
| `429 Too Many Requests` | A rate limit was reached. |
| `500 Internal Server Error` | Something failed inside the app. It is logged, and the message says only that something went wrong. |
| `503 Service Unavailable` | Too many uploads are waiting to be worked on already, or the mail server failed to take a message the request was for. Trying again later may well succeed. |

### Settings

Each setting is checked when the app starts, and the app refuses to start while
one it needs is missing or wrong, naming it, rather than failing later on the
first request that needs it. A signing key in `Jwt:SecretKey` has to be at
least 32 characters long, for example, and every rate limit at least 1.

### Deploying

Outside development the app refuses to start until each of these is set:

| Setting | Meaning |
| ------- | ------- |
| `ConnectionStrings:DefaultConnection` | The database. |
| `Jwt:SecretKey` | The key tokens are signed with, a secret of at least 32 characters. |
| `Email:Host`, `Email:SenderEmail` | The SMTP server; see [Password reset emails](#password-reset-emails). |
| `Frontend:BaseUrl` | Where the frontend is served from, which the emailed links lead to. |
| `FileUploadSettings:UploadPath` | A folder outside the app's own, which a new deployment may replace whole, along with anything kept in it. |
| `DataProtection:KeysPath` | A folder outside the app's own, for the keys that sign and encrypt the emailed links, the passkey ceremonies' state and the media links. |

On Windows the keys are encrypted with the machine's own key, so a copy of the
folder is of no use elsewhere. On Linux there is no such key and they are stored
unencrypted, so a backup of the folder has to be encrypted itself. Either way the
folder should be readable by the app's account alone. It has to be kept for as
long as the app runs: losing it stops every link and passkey ceremony in flight,
though nothing kept for longer.

Beside those:

| Setting | Meaning |
| ------- | ------- |
| `Cors:AllowedOrigins` | The frontend's origin, when it is served from another than the API's. |
| `AllowedHosts` | The API's host names, such as `api.example.com`, so that a request naming any other is refused. Any host is let through unless set. |
| `ForwardedHeaders:KnownProxies` | The address of a reverse proxy on another machine, so that the caller's address and scheme are taken from the headers it adds. One on this machine, such as IIS, needs nothing. |

The API is meant to be reached over HTTPS: a request over HTTP is redirected,
and a browser that has reached the API over HTTPS is told to keep to it for a
year. Every answer says that it is never to be read as another type than its
own, run as a page, or shown in a frame, as the API serves JSON, images and
videos, and never a page.

### Updating the database

Every change to the schema is a migration, which an existing database needs
applied:

```bash
dotnet ef database update -p AnimalClassifier.Infrastructure -s AnimalClassifier
```

`RemoveAnimalImages` drops the `AnimalImages` table, which nothing ever wrote
to, and `IndexRecognitionDates` indexes when each recognition was made, which
the activity chart reads by. `StoreRecognitionFileNames` keeps each
recognition's file by its name alone, where it kept the path it was served
under, as nothing serves that path any more. `AddRecognitionFeedback` adds the
table of feedback, whose rows go with their recognition. `AddRecognitionPlaces`
adds where the animal was found to each recognition, and `AddRecognitionNotes`
the user's note, both null for every one made before.

### Running the tests

The integration tests need [SQL Server LocalDB](https://learn.microsoft.com/en-us/sql/database-engine/configure-windows/sql-server-express-localdb). Each run creates its own database and drops it afterwards.

LocalDB is Windows' alone. Elsewhere, name a SQL Server in the
`TEST_SQL_CONNECTION` environment variable, without a database, such as
`Server=localhost,1433;User Id=sa;Password=...;TrustServerCertificate=True`.

```bash
dotnet test
```

They run on xUnit.net v3 and Microsoft.Testing.Platform, which `global.json`
opts `dotnet test` into, as the .NET 10 SDK asks.

Uploads are recognised by stand-ins for the model and for reading videos,
which a test tells what to see, and the stand-in for the model knows a handful
of animals of its own. `ImageClassifierTests` alone loads the trained
model, to show that the app still reads it correctly, and takes a few seconds
for it.

### Continuous integration

GitHub Actions builds and tests every pull request, and master after each
merge, with `.github/workflows/ci.yml`. It runs on Windows, for OpenCV and
LocalDB, and does what a clean clone would:

```bash
dotnet restore
dotnet build --no-restore --configuration Release
dotnet format --verify-no-changes --no-restore
dotnet test --no-build --configuration Release
```

A run that fails on formatting alone is fixed by running `dotnet format` and
committing what it changes.

## 📁 Project Structure

```
AnimalClassifier/                  The API: controllers, and how the app is put together
  Controllers/                     One per area, each only passing a request on and answering
  ErrorHandling/                   How every failure is answered, always as { message }
  Extensions/                      Service registration, a file per area, such as IdentityServiceCollectionExtension
  Cors/ RateLimiting/              Which origins may call the API, and the limits on its endpoints
  Hosting/                         The keys' folder and the proxies, which running deployed needs
  Identity/                        Identity's web half: the password check at sign-in, passkeys' WebAuthn, and the tokens that confirm an email
AnimalClassifier.Core/             What the app does
  Common/                          What every area uses
    Email/                         IEmailSender, which every email is sent through
    Exceptions/                    The refusals a service reports to the caller
    Models/                        Responses shared by every area, such as MessageResponse and PagedResult
    Settings/                      ISettings, which every settings class implements, and the frontend's settings
    Storage/                       IFileStorageService, which uploads are kept through, and temporary files
  Data/                            The entities, the repository per table they are read and written through, and the reports' queries
  Identity/                        Accounts and signing in; AccountName, AccountProfile and the roles sit here
    SecurityAlerts/                The emails sent when how an account signs in changes
    EmailConfirmation/             Confirming an account's email with a link mailed to it
    Authentication/                Registering, signing in, and the tokens a session runs on
    Passwords/                     The password rules, confirming one, and resetting a forgotten one
    Passkeys/                      Registering, using and removing passkeys
    Account/                       A signed-in user's own account: name, password, export, deletion
  Recognitions/                    Recognising animals, and reading the recognitions back; MediaFile, RecognitionMessages and RecognitionDetails, the shape every answer shows a recognition in, sit here
    Media/                         The expiring links an uploaded image or video is loaded by
    Classification/                What the model and the video reader are asked for, and the turns uploads wait for
    Uploads/                       Checking and storing an upload, and recording what was recognised in it
    Feedback/                      What users say of their recognitions, and checking it against the animals the model knows
    Places/                        Where a user found the animals, which only they are told
    Notes/                         What a user wrote down about a recognition, which only they are told
    History/                       A user's own recognitions, and clearing them
    Search/                        Finding animals by name
    Statistics/                    The totals, the animals recognised most, and the daily activity
    Collection/                    Every animal the model knows, and which of them a user has found
    Achievements/                  The levels and badges a user earns, worked out from their recognitions
    Training/                      Reviewing the feedback, summing it up, and exporting it to retrain the model on
  Admin/                           Locking users, granting the administrator role, and the audit log
AnimalClassifier.Infrastructure/   What Core's interfaces to the world outside the app are implemented with
  Data/                            The database's context and configurations, and each repository's and query's implementation
  Migrations/                      Every change to the schema
  Email/                           Sending email over SMTP, or into the log in development
  Storage/                         Keeping uploaded files on disk, a folder per user
  Classification/                  Running the trained model with ML.NET
  Imaging/                         Encoding an uploaded image afresh, and reading a video's frames, with OpenCV
AnimalClassifier.Tests/            Tests; each class that calls the API has an app and a database of its own
  Common/ Identity/ Recognitions/  The tests of each area, and the stand-ins they use
  Admin/
  ErrorHandling/ Settings/         How failures are answered, and the settings the app refuses to start without
  Hosting/                         The headers every answer carries, and the caller's address behind a proxy
  Support/                         The test app, ApiTest that most test classes start from, and DependencyOrder
```

The projects depend on each other in one direction. Core is what the app does,
and uses neither of the others. It reaches the database, the disk, mail, the
model and OpenCV through interfaces of its own, such as `IFileStorageService`
and `IImageClassifier`, which Infrastructure implements, and the parts of
Identity that need the HTTP request through `IPasswordSignInChecker` and
`IWebAuthnHandler`, which the API implements. The API puts them together and
serves them. `ProjectLayoutTests` fails when Core comes to use either project,
or a library other than the few it is built on.

Core is split by area rather than by kind of file, and each area into parts.
Everything a part needs sits in its folder, and the namespaces follow the
folders:

- the interface beside the service that implements it,
- the requests and responses it takes in `Models/`,
- its settings, which name their own section and mark what they need with
  attributes such as `[Required]`,
- the texts it shows the user, in a `<Part>Messages` class,
- any limit it enforces, on the class that enforces it, as with
  `AccountName.MaxLength`, `PasswordPolicy.MinLength` and
  `UploadValidator.MaxFileSize`.

The entities and the repositories' interfaces are Core's, in `Data/`, and
Infrastructure implements the repositories with Entity Framework Core, so Core
never depends on Infrastructure. Each table has a repository of its own, and
`IUnitOfWork` saves what they were given and runs several changes in one
transaction. What a report counts or searches, such as the statistics, is a
query of its own in `Data/Queries/` instead, so that a repository keeps to
storing and finding its table's rows, and a report's service depends on
nothing but what it reads. A read that serves a request can
take the request's cancellation token, since abandoning one loses nothing; a
write never does, so that a caller who goes away cannot leave a change half
made.

### Adding a feature

1. Give it a folder of its own: `Core/<Area>/<Part>/` for a part of an area,
   such as `Core/Recognitions/Uploads/`, or a new area beside the others.
2. Reach anything outside the app, such as a new library or service, through
   an interface in that folder, and implement it in
   `AnimalClassifier.Infrastructure`, in a folder named for what it does.
3. Have its services throw `RequestRefusedException`, `NotFoundException` or
   `AuthenticationFailedException` for anything the user should be told.
   `DomainExceptionFilter` answers them with 400, 404 and 401 and the message,
   so a controller has nothing to catch. Any other exception is logged and
   answered as a server error, and its message never reaches the caller.
4. Give its settings a class implementing `ISettings`, and add them with
   `services.AddSettings<TSettings>()`, which checks them as the app starts.
5. Register its services in its area's file in `AnimalClassifier/Extensions`,
   such as `AddApplicationRecognitions`, and call any new file's from
   `Program.cs`.
6. Test it from `AnimalClassifier.Tests/<Area>/`, with a class deriving from
   `ApiTest` to call it as a signed-in user would.

Core's areas depend on each other in one direction, in this order: Common,
Data, Identity, Recognitions, Admin. Each may use those before it and none
after, so Common uses no other area, and nothing uses Admin. The parts within
an area are held to an order of their own in the same way:

| Area | Order of its parts |
| ---- | ------------------ |
| Identity | SecurityAlerts, EmailConfirmation, Authentication, Passwords, Passkeys, Account |
| Recognitions | Media, Classification, Uploads, Feedback, History, Search, Statistics, Collection, Achievements, Training |

What an area's parts share sits in the area's own folder and uses none of
them. `CoreLayoutTests`, `IdentityLayoutTests` and `RecognitionsLayoutTests`
hold these orders and fail, naming the types, when a change breaks one; a new
area or part goes into its list after what it uses.
