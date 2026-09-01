/*
 * Copyright (c) 2010-2021 Belledonne Communications SARL.
 *
 * This file is part of linphone-android and is distributed under GPLv3.
 */
package org.linphone.notifications

import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent
import android.os.SystemClock
import org.linphone.LinphoneApplication.Companion.coreContext
import org.linphone.LinphoneApplication.Companion.ensureCoreExists
import org.linphone.activities.voip.CallActivity
import org.linphone.core.Call
import org.linphone.core.Core
import org.linphone.core.CoreListenerStub
import org.linphone.core.EcCalibratorStatus
import org.linphone.core.tools.Log

class D22CallControlReceiver : BroadcastReceiver() {
    companion object {
        private const val WEBRTC_ECHO_CANCELLER = "MSWebRTCAEC"
        private const val DEFAULT_SOFTWARE_AEC_DELAY_MS = 120
        private const val EXTRA_AEC_DELAY_MS = "delay_ms"

        // The incoming CallActivity can be recreated while the physical key is held.
        // Keep the cross-activity guard long enough for that transition; ACTION_UP
        // clears it immediately during normal operation.
        private const val ANSWER_KEY_SUPPRESSION_MS = 10000L
        private var calibrationInProgress = false

        @Volatile
        private var suppressAnswerKeyUntilElapsedRealtime = 0L

        fun suppressAnswerKeySequence() {
            suppressAnswerKeyUntilElapsedRealtime =
                SystemClock.elapsedRealtime() + ANSWER_KEY_SUPPRESSION_MS
        }

        fun isAnswerKeySequenceSuppressed(): Boolean {
            return SystemClock.elapsedRealtime() < suppressAnswerKeyUntilElapsedRealtime
        }

        fun clearAnswerKeySequenceSuppression() {
            suppressAnswerKeyUntilElapsedRealtime = 0L
        }

        private val calibrationListener = object : CoreListenerStub() {
            override fun onEcCalibrationResult(
                core: Core,
                status: EcCalibratorStatus,
                delayMs: Int
            ) {
                Log.i("[D22 Audio] AEC calibration status=[$status], delay=[$delayMs] ms")
                if (status != EcCalibratorStatus.InProgress) {
                    calibrationInProgress = false
                    core.removeListener(this)
                    logAudioDiagnostics(core)
                }
            }
        }

        private fun logAudioDiagnostics(core: Core) {
            val call = core.currentCall ?: core.calls.firstOrNull()
            Log.i(
                "[D22 Audio] core ecEnabled=[${core.isEchoCancellationEnabled}], " +
                    "ecLimiterEnabled=[${core.isEchoLimiterEnabled}], " +
                    "calibration=[${core.echoCancellationCalibration}] ms, " +
                    "calibrationRequired=[${core.isEchoCancellerCalibrationRequired}], " +
                    "builtinEc=[${core.hasBuiltinEchoCanceller()}], " +
                    "filter=[${core.echoCancellerFilterName}], " +
                    "micGain=[${core.micGainDb}] dB, playbackGain=[${core.playbackGainDb}] dB"
            )
            Log.i(
                "[D22 Audio] input=[${core.defaultInputAudioDevice?.id}], " +
                    "output=[${core.defaultOutputAudioDevice?.id}], " +
                    "callState=[${call?.state}], callEc=[${call?.isEchoCancellationEnabled}], " +
                    "callEcLimiter=[${call?.isEchoLimiterEnabled}]"
            )
        }
    }

    override fun onReceive(context: Context, intent: Intent) {
        ensureCoreExists(context.applicationContext, false)

        val core = coreContext.core
        when (intent.action) {
            NotificationsManager.INTENT_D22_AUDIO_DIAGNOSTICS_ACTION -> {
                logAudioDiagnostics(core)
                return
            }
            NotificationsManager.INTENT_D22_AUDIO_ENABLE_AEC_ACTION -> {
                core.isEchoCancellationEnabled = true
                Log.i("[D22 Audio] Enabled echo cancellation")
                logAudioDiagnostics(core)
                return
            }
            NotificationsManager.INTENT_D22_AUDIO_FORCE_WEBRTC_AEC_ACTION -> {
                val delayMs = intent.getIntExtra(
                    EXTRA_AEC_DELAY_MS,
                    DEFAULT_SOFTWARE_AEC_DELAY_MS
                ).coerceAtLeast(1)
                core.echoCancellerFilterName = WEBRTC_ECHO_CANCELLER
                core.isEchoCancellationEnabled = true
                core.config.setInt("sound", "ec_delay", delayMs)
                Log.i(
                    "[D22 Audio] Forced software echo canceller " +
                        "[$WEBRTC_ECHO_CANCELLER], delay=[$delayMs] ms"
                )
                logAudioDiagnostics(core)
                return
            }
            NotificationsManager.INTENT_D22_AUDIO_CALIBRATE_AEC_ACTION -> {
                if (!calibrationInProgress) {
                    calibrationInProgress = true
                    core.addListener(calibrationListener)
                    Log.i("[D22 Audio] Starting echo canceller calibration")
                    core.startEchoCancellerCalibration()
                } else {
                    Log.w("[D22 Audio] Echo canceller calibration is already running")
                }
                return
            }
        }

        val call = core.currentCall ?: core.calls.firstOrNull()
        if (call == null) {
            Log.w("[D22 Call Control] Ignored hardware-key command: no call")
            return
        }

        if (intent.action == NotificationsManager.INTENT_D22_HANGUP_CALL_ACTION) {
            Log.i("[D22 Call Control] Hardware key terminating call")
            if (call.state == Call.State.IncomingReceived ||
                call.state == Call.State.IncomingEarlyMedia
            ) {
                coreContext.declineCall(call)
            } else {
                coreContext.terminateCall(call)
            }
            return
        }

        if (intent.action != NotificationsManager.INTENT_D22_SHOW_OR_ANSWER_CALL_ACTION) return

        if (call.state == Call.State.IncomingReceived ||
            call.state == Call.State.IncomingEarlyMedia
        ) {
            Log.i("[D22 Call Control] Hardware key answering call")
            suppressAnswerKeySequence()
            coreContext.answerCall(call)
        } else {
            Log.i("[D22 Call Control] Hardware key restoring full-screen call UI")
            val callIntent = Intent(context, CallActivity::class.java)
            callIntent.addFlags(
                Intent.FLAG_ACTIVITY_NEW_TASK or
                    Intent.FLAG_ACTIVITY_REORDER_TO_FRONT or
                    Intent.FLAG_ACTIVITY_SINGLE_TOP
            )
            context.startActivity(callIntent)
        }
    }
}
