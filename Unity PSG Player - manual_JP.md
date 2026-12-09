# Unity PSG Player

Unity上でレトロゲーム機などのPSG（Programmable Sound Generator）音源を鳴らすライブラリです。  
演奏データはMML（Music Macro Language）のテキストで、楽譜を文字で記述するため、手軽に音楽データを作成できます。  
ファミコンの音源に似た（DPCMを除く）表現ができるように設計しています。  

* 音色は、矩形波4種類、三角波、ノイズ2種類が鳴らせます。三角波は4bit波形です。
* 演奏表現として、スイープ、LFO（ビブラート）、音量エンベロープが使えます。

> ファミコン音源の完全再現は目標にしていません。（めんどくさいので。）  
> あくまでも、別途サウンドクリップなどを用意しないで、Unityだけで音を鳴らす目的で制作しています。  

PSG Playerはモノフォニック（単音）で発音します。  
ファミコンの4音（DPCMを除く）などを再現するには、PSG Playerを複数設置して同時に再生することで対応します。  

---

* [Unity PSG Player](#unity-psg-player)
  * [クイックガイド](#クイックガイド)
    * [基本的な使い方](#基本的な使い方)
    * [マルチチャンネルの使い方](#マルチチャンネルの使い方)
  * [MMLデータの作り方](#mmlデータの作り方)
  * [MML](#mml)
  * [構成](#構成)
  * [サンプルレートについて](#サンプルレートについて)
  * [演奏表現](#演奏表現)
  * [レンダリング](#レンダリング)
  * [シーケンスデータ](#シーケンスデータ)
    * [シーケンスコマンド](#シーケンスコマンド)
  * [マルチチャンネル時のチャンネル間同期について](#マルチチャンネル時のチャンネル間同期について)
    * [Channel Sync の原理](#channel-sync-の原理)
    * [注意点](#注意点)
  * [DPCM](#dpcm)
  * [波形メモリ音色](#波形メモリ音色)
  * [WebGLでのAudioClip](#webglでのaudioclip)
  * [ゲームボーイのノイズ音色について](#ゲームボーイのノイズ音色について)

---

## クイックガイド

### 基本的な使い方

1. PSG Playerプレハブをヒエラルキーに置きます。  
![fig01](./img/fig01.png)

2. 操作するスクリプトでPSGPlayerクラス変数を用意し、設置したPSG Playerオブジェクトをアタッチします。  
![fig02](./img/fig02.png)

3. PSGPlayerの[mmlString](./Unity%20PSG%20Player%20-%20Script%20refernce_JP.md#mmlString)変数に記述したMMLが、[Play()](./Unity%20PSG%20Player%20-%20Script%20refernce_JP.md#play)で再生されます。  
MMLについては「[MMLリファレンス](./Unity%20PSG%20Player%20-%20MML%20reference_JP.md)」を参照してください。  
![fig03](./img/fig03.png)

### マルチチャンネルの使い方

1. 必要なチャンネル数に合わせてPSG Playerプレハブを置きます。  
![fig04](./img/fig04.png)

2. 適当なゲームオブジェクトにMultiChannelControllerスクリプトをアタッチします。  
3. インスペクターからMultiChannelControllerの[psgPlayers](./Unity%20PSG%20Player%20-%20Script%20refernce_JP.md#psgplayers)に、設置したPSG Playerを割り当てます。  
![fig05](./img/fig05.png)

4. MultiChannelControllerの[multiChMMLString](./Unity%20PSG%20Player%20-%20Script%20refernce_JP.md#multichmmlstring)変数にMMLを入れて、[SplitMML()](./Unity%20PSG%20Player%20-%20Script%20refernce_JP.md#splitmml)で各チャンネルにMMLを分配し、[PlayAllChannels()](./Unity%20PSG%20Player%20-%20Script%20refernce_JP.md#playallchannels)で再生されます。  
![fig06](./img/fig06.png)

## MMLデータの作り方

`v0.9.12beta`  

現状ではMMLを書くためのエディタなどは用意していません。  
お手数ですが、サンプルシーンとテキストエディタを併用して作成してください。  
将来的には、Visual Studio Codeを使って作りやすくする予定です。  

DPCM、波形メモリ音源、ゲームボーイノイズ音色は、「Tools」フォルダに補助ツールを用意してますのでご活用ください。

## MML

**MML（Music Macro Language）** は、音符、音の長さ、オクターブなどをアルファベット（例：cdefgab）と数字で記述し、コンピュータで音楽を自動演奏させるテキストベースのデータ記述言語です。  
Unity PSG Playerで扱えるMMLについては「[MMLリファレンス](./Unity%20PSG%20Player%20-%20MML%20reference_JP.md)」を参照してください。  

## 構成

### ファイル構成

` 主要な一部を抜粋 `

```text

uPSG Player
├─ PSG Player (Prefab)
├─ Scripts/
│  ├─ PSGPlayer.cs (メイン)
│  ├─ MMLDecoder.cs (サブ)
│  ├─ MultiChannelController.cs (サブ)
│  ├─ DpcmConverter.cs
│  ├─ Classes/
│  └─ Constants/
└─ Samples/
   ├─ Scenes/ (各種サンプルシーン)
   └─ Scripts/ (サンプルシーンで利用するスクリプト)

```

Unity PSG Playerは、

* シーケンスデータに沿って音を生成する「**PSG Player**」
* MMLをシーケンスデータに変換する「**MML Decoder**」
* MMLを分割する「**MultiChannelController**」

で構成されています。  

単音で使用する場合はMultiChannelControllerは必要ありません。  
また、PSG Playerで生成した音を鳴らすためにAudioSourceコンポーネントが必要になります。  

![composition1](./img/PSG%20Player%2001.drawio.svg)

**PSG Player**は、楽譜情報を文字列で記載したMMLを[mmlString変数](./Unity%20PSG%20Player%20-%20Script%20refernce_JP.md#mmlstring)に保持しますが、実際に音を生成するためにはList配列のシーケンスデータ[seqList変数](./Unity%20PSG%20Player%20-%20Script%20refernce_JP.md#seqlist)にする必要があります。  

MMLからシーケンスデータへの変換は、**MML Decoder**で行います。  
MML Decoderは、MMLを1文字ずつ解析し、「[コマンド](#シーケンスコマンド)・パラメータ・長さ」のイベントデータに変換して、[シーケンスデータ](#シーケンスデータ)にまとめて返します。  
再生時やレンダリング時には、シーケンスデータを順次処理して、音程や音量を計算し、矩形波（パルス波）・三角波・ノイズを単音（モノフォニック）で生成します。  

音の生成方法は、大分して「**ストリーム再生**」と「**レンダリング**」の二通りあります。  
ストリーム再生中のAudioClipは、必要なバッファ分のデータを順次要求し、その都度PSG Playerが波形データを計算します。  
レンダリングは、シーケンス全体をサンプル毎に計算し、波形データを生成します。  
レンダリングしたデータは、通常のAudioClipとして扱うことができます。  

シーケンスデータは、JSON形式でエクスポート・インポートすることができます。  

![composition2](./img/PSG%20Player%2002.drawio.svg)

マルチチャンネルMMLを振り分けるのには、**MultiChannelController**を使います。  
MMLの行ごとに処理し、行頭の文字で振り分けるチャンネルを決定します。  
詳しくは「[MMLリファレンス](./Unity%20PSG%20Player%20-%20MML%20reference_JP.md#トラックのヘッダー)」を参照してください。  
MultiChannelControllerはMMLの分配の他に、各PSG Playerのコントロールをまとめて行うことができます。  
また、各PSG Playerで生成した波形データをミックスして一つのAudioClipとして出力することもできます。

効果音をPSGで鳴らす場合、レトロゲーム機などではBGMの1チャンネルの演奏を中断してリアルタイムで効果音を再生していましたが、
PSG Playerでは先読みして演奏した音がバッファリングされる仕様なので、効果音をタイミングよく再生することができません。  
PSG Playerで効果音を再現するには、効果音専用のPSG Playerを別で用意し、BGMの1チャンネルをミュートすることで対応してください。  

なお、マルチチャンネルでPSG Playerを使う場合、AudioMixerを利用すると音量の調整などがしやすくなります。  

## サンプルレートについて

PSG Playerでは生成するAudioClipのサンプルレートを設定できます。  
サンプルレートは1秒間に入るサンプル数です。  
1サンプル毎に処理を行うので、サンプルレートを高くするとCPU負荷も高くなります。  

また、サンプルレートは生成する音の周波数の上限にも影響します。  
音色によって1波長に必要なサンプル数は以下の通りです。  

| 音色 | サンプル数 |
| :---- | :---- |
| 矩形波 | 2サンプル |
| 25%(75%)パルス波 | 4サンプル |
| 12.5%パルス波 | 8サンプル |
| 三角波 | 32サンプル |

問題なく出せる音の周波数は、サンプルレートを上記のサンプル数で割った値となるので、~~特に三角波は最高音程が低くなります。~~  

`v0.9.2beta`三角波の生成ロジックを少し変更したので、矩形波と同程度の高音まで出せるようになりました。

※あくまでも期待通りの音程が出せる上限であり、高音になると音色は崩れていきます。  
 デフォルトのサンプリングレートでは、ちゃんとした音が出るのはおおよそ7オクターブ目(o7)ぐらいまでです。  
※ノイズは独特な処理をしているので、サンプルレートが低いと高音で音量が下がります。  

## 演奏表現

PSG Playerでは、演奏表現として**ボリュームエンベロープ・スイープ・LFO**が使えます。  
ただし、ノイズ音色および周波数指定で出した音は、ピッチ変化の効果があるスイープとLFOは無効になります。  

## レンダリング

`v0.9.6beta`

PSG PlayerはAudioClip.Create()のStreamを使うことを前提に開発してきました。  
ストリーム再生は負荷を分散するのでBGMのような長時間のシーケンスでもそこそこレスポンスよく演奏することができます。  
ただ、Create()を呼んだ時点でバッファリングが発生するため、タイミングにシビアな効果音を鳴らすには少し懸念がありました。  
  
レンダリングはシーケンス全体をAudioClipの波形データとして出力します。  
この波形データを事前に作っておくことで、通常の音源ファイルを鳴らすのと同等のパフォーマンスができるようになります。  
しかし、レンダリングは負荷が高いので、長時間の演奏を変換するとフリーズが発生します。  
  
非同期レンダリングを使うと、一定間隔ごとにメインスレッドに戻るので負荷を分散できます。  
その代わり、レンダリングを完了するまでの時間は伸びます。  
用途に合わせてストリーム、レンダリング、非同期レンダリングを使い分けるのをお勧めします。  
  
~~なお、レンダリングの際はシーケンスのループコマンド（MMLのループ「L」）は無効になります。~~  
（Unityの謎仕様で、音源ファイルに埋め込んだループポイントはAudioClipに反映されるのに、Createで作ると入れる手段がないという…）
`v0.9.12beta`  
レンダリング時のループコマンド（[MMLのループ「L」](/Unity%20PSG%20Player%20-%20MML%20reference_JP.md)）に対応しました。  
但し、Update()内で再生状況を確認してループポイントに飛ばしているので、1フレーム程度の誤差が出る可能性があります。  

ちなみにWebGLではAudioClip.Create()のStreamが非対応（鳴るけどバッファが更新されない）ですが、レンダリングしたAudioClipは再生することができます。

## シーケンスデータ

PSG Playerのシーケンスデータ[seqList](./Unity%20PSG%20Player%20-%20Script%20refernce_JP.md#seqlist)は、SeqEventクラスのList\<T\>で構成されています。  
再生時やレンダリング時には、このListを順に処理していき、ループやリピートではインデックスを戻す制御をします。  

SeqEventクラスは、コマンド(seqCmd)・パラメータ(seqParam)・長さ(seqStep)のメンバ変数を持ちます。  
コマンドは、enum（列挙型）の[SEQ_CMD](#シーケンスコマンド)に定数として定義されています。  
パラメータは、コマンドを実行するのに必要な値を指示します。  
パラメータを必要としないコマンドでも、何かしらの値を入れておきます（基本は0）。  

長さは、次のイベントまでの時間をtick単位で指示します。  
1tickの長さは、[tickPerNote](./Unity%20PSG%20Player%20-%20Script%20refernce_JP.md#tickpernote)で指定した分解能（tick/note）とテンポ（note/60sec）から求められます。  
音符（NOTE_ON）と休符（REST）以外は、長さは0になります。  

シーケンスデータは、[tickPerNote](./Unity%20PSG%20Player%20-%20Script%20refernce_JP.md#tickpernote)と合わせて[GetSeqJson()](./Unity%20PSG%20Player%20-%20Script%20refernce_JP.md#getseqjson)・[SetSeqJson()](./Unity%20PSG%20Player%20-%20Script%20refernce_JP.md#setseqjson)で外部との受け渡しができます。  
また、シリアライズすることで[ExportSeqJson()](./Unity%20PSG%20Player%20-%20Script%20refernce_JP.md#exportseqjson)・[ImportSeqJson()](./Unity%20PSG%20Player%20-%20Script%20refernce_JP.md#importseqjson)でJSON形式の文字列をエクスポート・インポートできます。

### シーケンスコマンド

`v0.9.10beta`

| SEQ_CMD | seqParam |
| :--- | :--- |
| PROGRAM_CHANGE | 音色番号 |
| SET_TEMPO | テンポ指定 |
| TUNE | o4aの周波数 |
| NOTE_ON | ノートナンバー[^1] |
| REST | 0 |
| NOTE_TIE | 0 |
| GATE_STEP_RATE | ゲート長の割合 |
| DIRECT_FREQ | 周波数 |
| VOLUME | 音量 |
| ENV_ON | エンベロープID（0でオフ） |
| ENV_PARAM_START | エンベロープID |
| ENV_PARAM | 音量（-1でループポイント） |
| ENV_PARAM_END | 0 |
| SWEEP | スイープ変化量 |
| LFO_SET | LFO ID（0でオフ） |
| LFO_DELAY | LFOディレイ |
| LFO_SPEED | LFOスピード |
| LFO_DEPTH | LFOデプス |
| LFO_PARAM_END | 0 |
| DPCM | DPCM音源ID |
| WAVE_TABLE | 波形メモリ音源ID |
| WAVE_PARAM_START | 波形メモリ音源ID |
| WAVE_PARAM | 波形パラメータ |
| WAVE_PARAM_END | 0 |
| LOOP_POINT | 0 |
| REPEAT_START | 0 |
| REPEAT_END | リピート回数 |
| CH_SYNC | 0 |
| END_OF_SEQ | 0 |

[^1]: ノートナンバーが負の値（ノートナンバー*-1）の場合は、タイで繋がる音としてゲートを100%にします。  

## マルチチャンネル時のチャンネル間同期について

`v0.9.8beta`

マルチチャンネルで再生する場合、各チャンネルは独立して時間を計算します。  
倍精度で計算するので誤差は起きにくいですが、ループで繰り返すと積算して気になるレベルまでズレる可能性があります。  
そこで、チャンネル間の位置を合わせる仕組みを、Channel Sync Markerとして用意しました。  

### Channel Sync の原理

各チャンネルの同じ（であって欲しい）タイミングにChannel Sync Markerを置きます。  

![ChannelSync1](./img/ChannelSync01.drawio.svg)

&nbsp;  
先に到達したMarkerの位置を記録します。

![ChannelSync2](./img/ChannelSync02.drawio.svg)

&nbsp;  
遅れて到達したMarkerは、登録された位置で到達済みとみなして、次の音符・休符の長さを調整します。

![ChannelSync3](./img/ChannelSync03.drawio.svg)

&nbsp;  
結果として、Marker直後の音符・休符の長さはズレた分だけ短くなり、イベント終了後の位置が同じになります。

![ChannelSync4](./img/ChannelSync04.drawio.svg)

### 注意点

上記の仕組みから、Channel Sync Markerの位置で同期するのではなく、**Marker直後の音符・休符の後で同期**します。  
ループさせる場合、シーケンスの一番最後にMarkerを置いても、ズレを調整する音符・休符が無いので効果が出ません。  
1小節前や1拍前などにMarkerを置いてください。  

チャンネル間のズレは、0.5秒以内で許容されます。  
これは、リピート内で同じMarkerが呼び出されたときに、意図しない動作とならないための対策です。  

Markerはシーケンス内に複数置くことができますが、各チャンネルでの出現順に対応します。  
例えば、Aチャンネルで1,2,3小節の頭、Bチャンネルで1,3小節の頭にMarkerを置いた場合、1小節目では同期しますが、Aチャンネルの2小節目はBチャンネルの3小節目に対応するので、大抵は前述の0.5秒の許容範囲から外れるため、ちゃんと動作しません。
基本的には、全チャンネルで同じタイミングにMarkerを置くようにしてください。  

## DPCM

`v0.9.9beta`

DPCMとは差分パルス符号変調のことで、前のデータとの『差分』だけを記録することで、データ量を減らす技術です。  
Unity PSG PlayerでのDPCMは、ファミコンと同等のロジックでエンコード・デコードされます。  
ファミコンでは極限までハードウェアを簡略化した「1ビットの上げ下げロジック」で動いています。  
この割り切ったシンプルな仕組みにより、ファミコン特有の粗いサウンドになっています。  

**使い方**  

1. [DpcmConverter](./Unity%20PSG%20Player%20-%20Script%20refernce_JP.md#class-dpcmconverter)でオーディオクリップをDPCMデータに変換する。  
2. PSGPlayerのdpcmDataListにDPCMデータを追加する。  
3. MMLでDPCMを指定して音符で再生する。  

DPCMデータは、DpcmConverterでバイト配列として用意します。  
PSGPlayerで再生できるDPCMデータは、DcpmConverterで生成したデータでのみ動作を確認しています。  
他のアプリなどで作成したDPCMファイルが使えるかは未確認です。  

DPCMのサンプルレートは、ファミコンと同じ16種類の周波数が用意されてます。  
いずれかのサンプルレートを指定して、DPCMデータを作成します。

| 周波数(Hz) | DPCM_RATE_INDEX | NoteNum % 16 |
| :--- | :--- | :--- |
| 4181.71 *(最低音質)* | Rate_4_18kHz | 0 |
| 4709.93 | Rate_4_71kHz | 1 |
| 5323.04 | Rate_5_32kHz | 2 |
| 5977.14 | Rate_5_98kHz | 3 |
| 6741.41 | Rate_6_74kHz | 4 |
| 7581.40 | Rate_7_58kHz | 5 |
| 8555.77 | Rate_8_56kHz | 6 |
| 9675.25 | Rate_9_68kHz | 7 |
| 10793.81 | Rate_10_79kHz | 8 |
| 12193.30 | Rate_12_19kHz | 9 |
| 14149.33 *(ドラムのタム等で定番)* | Rate_14_15kHz | 10 |
| 16919.19 | Rate_16_92kHz | 11 |
| 19678.96 | Rate_19_68kHz | 12 |
| 24283.47 | Rate_24_28kHz | 13 |
| 28532.74 | Rate_28_53kHz | 14 |
| 33144.13 *(最高音質・ボイス等で定番)* | Rate_33_14kHz | 15 |

用意したDPCMデータを、PSGPlayer内のList型[dpcmDataList](./Unity%20PSG%20Player%20-%20Script%20refernce_JP.md#dpcmdatalist)変数に入れて準備完了です。  
MMLでは、コマンド[p\<num\>](./Unity%20PSG%20Player%20-%20MML%20reference_JP.md#pnumdpcm)でDPCM音色を宣言し、パラメータの数値でdpcmDataListのインデックスを指定します。  
これにより、複数のDPCMデータを切り替えて再生することができます。  
音符が出現すると、ノートナンバーを16で割った剰余で指定されたサンプルレートで再生されます。  
再生される時間は、ノートの音長に紐付きます。  
DPCMよりノートの音長が長い場合は、再生後は無音になります。

尚、ファミコンDPCMのロジックの仕様により、特に高い音で再生される音量が小さくなります。  
必要であれば、AudioSourceのボリュームを上げたりして対処してください。

## 波形メモリ音色

`v0.9.10beta`

波形メモリ音源とは、自由に作成（またはサンプリング）した1サイクル分（1周期分）の短い波形データを小さなメモリに記憶させ、それを高速でループ再生して音を作る音源方式です。  
音の波形の1周期分（時間軸を4〜64分割程度、音の高さを16〜256段階程度で表現）をメモリに書き込み、そのデータをグルグルと連続でループさせて音階を作ります。  
これにより矩形波以外の音を出すことができます。  
**但し、現状ではディスクシステム(FDS)のような周波数変調には対応していません。**  

Unity PSG Playerでは、波形データをMMLで記述して利用することができます。  
MMLの書き方は、MMLリファレンスの[波形メモリ定義](./Unity%20PSG%20Player%20-%20MML%20reference_JP.md#wnumlengthresolutionparam1param2paramlength波形メモリ定義)および[波形メモリ音色](./Unity%20PSG%20Player%20-%20MML%20reference_JP.md#wnum-波形メモリ音色)を参照してください。  

「Tools」フォルダ内にある「WavetableEditor」シーンを使用すると、波形データを視覚的に生成することができます。  
使い方はScriptフォルダ内の「WavetableEditor.cs」を参照してください。  

## WebGLでのAudioClip

UnityのWebGLビルドにおける AudioClip.Create は部分的にのみサポートされています。  
ストリーミングをサポートしていないので、レンダリングして再生する必要があります。  
また、WebGLプラットフォームでは、オーディオデータの読み込みやサンプルデータの処理が非同期的に行われる場合があります。  
そのため、レンダリング直後に再生すると、曲の途中までしか再生されない症状が発生します。  
再生する前に **audioSource.clip.loadState == AudioDataLoadState.Loaded** であるかをコルーチン等で待機・確認する必要があります。  

``` C# sample.cs
    AudioClip audioClip = psgPlayer.ExportRenderedAudioClip(false);
    audioSource.clip = audioClip;
    StartCoroutine("WaitForClipLoadedThenPlay");

    private IEnumerator WaitForClipLoadedThenPlay()
    {
        while (audioSource.clip.loadState != AudioDataLoadState.Loaded)
        {
            yield return null;
        }
        audioSource.Play();
    }
```

## ゲームボーイのノイズ音色について

`v0.9.11beta`

波形メモリ音源のデモ用にDr.マリオの曲を打ち込んでいるときに、気付きました。  
ゲームボーイのノイズ音色ってファミコンと違うんだな、と。（当たり前なんですが。）  
そこで、GBノイズ音色を追加することにしました。  

ゲームボーイのノイズは、そもそも疑似乱数のロジックがファミコンと違いますが、長周期ノイズと短周期ノイズの2種類を切り替えられる点は共通しています。  
また、周波数もファミコンの16種類に対して14×8=112通りの指定ができます。（同じ周波数になるがいくつかあるので、112種類にはなりません。）  

Unity PSG Playerでは、MMLの@7でゲームボーイの長周期ノイズ、@8で短周期ノイズを指定します。  
周波数はノートナンバー0～111に割り当てられます。  
欲しい周波数の音程を割り出しやすくするために、「Tools」フォルダ内に「GBNoiseFinder」シーンを用意しました。  
このツールを使うと、必要なノイズのノートナンバーや音程が判別できるので、曲作りにご活用ください。  
