# Unity PSG Player

[English](README.md)

Unity上でレトロゲーム機などのPSG（Programmable Sound Generator）音源（いわゆる8ビットサウンド・ピコピコサウンド）を生成するライブラリです。  
演奏データはMML（Music Macro Language）のテキストで、楽譜を文字で記述するため、スクリプトのみで手軽に音楽データを作成できます。  
ファミコン（及びゲームボーイ）の音源に似た表現ができるように設計しています。  
ライブラリには波形ファイルを一切含まないため、ビルド後の容量を削減できます。  
また、ゲーム中にストリーム再生出来るように、できるだけCPU負荷を抑えています。  
UnityのC#スクリプト且つ、標準クラスのみで出来ているので、カスタマイズも容易です。

## 動機

Unityで、ボタンを押した際に効果音を鳴らしたいと思ったときに、ほんの0.1秒のサウンドファイルを作ったり探したりして用意するのが億劫になりました。  
そこで、スクリプトのみで効果音やBGMが作れたらいいなと思い、作り始めました。

## できること

* 音色は、矩形波4種類、三角波、ノイズ4種類、波形メモリ音源、DPCMが鳴らせます。三角波は4bit波形です。
* 演奏表現として、スイープ、LFO（ビブラート）、音量エンベロープが使えます。

> ファミコン音源の完全再現は目標にしていません。（めんどくさいので。）  
> あくまでも、別途サウンドクリップなどを用意しないで、Unityだけで音を鳴らす目的で制作しています。  

詳細は[マニュアル](./Unity%20PSG%20Player%20-%20manual_JP.md)・[スクリプトリファレンス](./Unity%20PSG%20Player%20-%20Script%20refernce_JP.md)・[MMLリファレンス](./Unity%20PSG%20Player%20-%20MML%20reference_JP.md)を参照してください。

## 使用用途

* レトロ調ゲームのBGMや効果音に。
* ちょっとした効果音を一々作ったり探したりするのが面倒なとき。
* 自分みたいなオジサンがノスタルジックな気分になりたいときに。

## 動作環境

* Unity 2022.3(LTS)以上

> 上記以前のバージョンでも動作する気はしますが未確認。

## 対応プラットホーム

* 動作確認済み
  * Windows
  * Android
* 一部対応
  * Web GL（ストリーミングは非対応）
* 未検証
  * 上記以外

> Web GLは、ブラウザーが動的ストリーミングをサポートしていないので、レンダリングのみ対応。  
> その他プラットホームは、単に自分では確認できる環境がないので、報告してもらえると助かります。

## クイックガイド

* [Releases](https://github.com/bokanushi-design/Unity-PSG-Player/releases)ページからunitypackageをダウンロードして、プロジェクトにインポートします。
* [Unity Asset Store](https://assetstore.unity.com/packages/tools/audio/psg-player-417628)で入手することもできます。

### 基本的な使い方

1. PSG Playerプレハブをヒエラルキーに置きます。  
![fig01](./img/fig01.png)

2. 操作するスクリプトでPSGPlayerクラスのインスタンスを用意し、設置したPSG Playerオブジェクトをアタッチします。  
![fig02](./img/fig02.png)

3. PSGPlayerの[mmlString](./Unity%20PSG%20Player%20-%20Script%20refernce_JP.md#mmlstring)変数に記述したMMLが、[Play()](./Unity%20PSG%20Player%20-%20Script%20refernce_JP.md#play)で再生されます。  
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

## アップデート（するかも）予定

* Visual Studio Code用 MMLエクステンション

> UnityでMMLエディタを作るのは大変なので、Visual Studio Codeで作れるようにする予定。  
> できればVSCから直接PSGを鳴らせる仕組みも用意したい。  

## 更新履歴

* `v1.0.0`
  * 一通り入れたかった機能が揃ったので正式バージョンとする
  * MultiChannelControllerのSplitMML()でコメントに対応
  * サンプルシーンのWebGLでの不具合を修正
* `v0.9.12 beta`
  * レンダリングしたAudioClipのループポイントからのループ再生に対応
  * MultiChannelControllerでミックスしたAudioClipのクラス内再生に対応
  * 各サンプルシーンのWebGL対応
* `v0.9.11 beta`
  * ゲームボーイのノイズ音色に対応
  * 一部の定数を見直し
  * ツール関連を「Samples」フォルダから「Tools」フォルダに移動
* `v0.9.10 beta`
  * 波形メモリ音源に対応
  * WebGLでの再生時の不具合を修正
  * AudioClipToDPCMが原因でビルドできない不具合を修正
* `v0.9.9 beta`
  * DPCMに対応
* `v0.9.8 beta`
  * クラス名が機能と合わなくなったのでMMLSplitterをMultiChannelControllerに変更
  * ChannelSyncMaakerを追加
* `v0.9.7 beta`
  * NoteSyncMuteを追加
* `v0.9.6 beta`
  * 非同期レンダリングに対応
* `v0.9.5 beta`
  * 周波数指定の発音に対応
* `v0.9.4 beta`
  * レンダリング機能を追加
  * リピートのネストに対応
* `v0.9.3 beta`
  * シーケンスデータのJSON形式でのエクスポートとインポートに対応
* `v0.9.2 beta`
  * 三角波の高音域の挙動を変更
* `v0.9.1 beta`
  * PSG PlayerクラスのtickPerNoteをpublicに変更
* `v0.9 beta`
  * とりあえず動くと思うバージョン  

## 参考資料

NESSOUND.TXT <https://www.nesdev.org/NESSOUND.txt>  
<https://www.chciken.com/tlmboy/2025/03/24/gameboy-apu-noise.html>  
<https://dic.nicovideo.jp/a/fc%E9%9F%B3%E6%BA%90>  
<https://dic.nicovideo.jp/a/gb%E9%9F%B3%E6%BA%90>

## ライセンス

* MITライセンス
* This library is under the MIT License.
