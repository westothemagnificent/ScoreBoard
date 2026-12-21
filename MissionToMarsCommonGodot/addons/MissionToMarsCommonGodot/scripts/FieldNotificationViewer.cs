using Godot;
using System;
using System.Collections.Generic;

namespace MissionToMarsCommonGodot;

public partial class FieldNotificationViewer : Control {
    // vars

    public SortedSet<FieldNotification> notifications = new SortedSet<FieldNotification>();
    public bool hasNotificationOnScreen => currentNotification != null;

    private FieldNotification currentNotification;

    private float notificationTimeLeft;

    // events

    private event FieldNotificationOnScreenEvent fieldNotificationOnScreenEvent;
    private event FieldNotificationAllClearedEvent fieldNotificationAllClearedEvent;

    // godot functions

    public override void _Process(double delta) {
        if (!hasNotificationOnScreen) { return; }

        notificationTimeLeft = Mathf.Max(notificationTimeLeft - (float) delta, 0);

        if (notificationTimeLeft == 0) {
            popNotification();
        }
    }

    // api

    public FieldNotification pushNotification(PackedScene scene) {
        return pushNotification(scene?.Instantiate<FieldNotification>());
    }

    public FieldNotification pushNotification(FieldNotification notification) {
        if (notification == null) { return notification; }

        if (notification.IsInsideTree()) {
            GD.PrintErr("Field notification should not be inside tree already");
            return notification;
        }

        notifications.Add(notification);

        updateNotifications();

        return notification;
    }
    
    public bool cancelNotification(FieldNotification notification) {
        return removeNotification(notification);
    }

    public void whenFieldNotificationOnScreen(FieldNotificationOnScreenEvent fieldNotificationEvent) {
        fieldNotificationOnScreenEvent += fieldNotificationEvent;
    }

    public void whenFieldNotificationAllCleared(FieldNotificationAllClearedEvent fieldNotificationEvent) {
        fieldNotificationAllClearedEvent += fieldNotificationEvent;
    }

    public void removeWhenFieldNotificationOnScreen(FieldNotificationOnScreenEvent fieldNotificationEvent) {
        fieldNotificationOnScreenEvent -= fieldNotificationEvent;
    }

    public void removeWhenFieldNotificationAllCleared(FieldNotificationAllClearedEvent fieldNotificationEvent) {
        fieldNotificationAllClearedEvent -= fieldNotificationEvent;
    }

    // functions

    private void updateNotifications() {
        if (notifications.Count == 0) {
            bool popped = tryPopCurrentFromScreen();

            // Nothing to show
            if (popped) { fieldNotificationAllClearedEvent?.Invoke(); }
            return;
        }

        FieldNotification highestPriority = notifications.Max;

        // still the highest priority
        if (currentNotification == highestPriority) {
            return;
        }

        tryPopCurrentFromScreen();

        currentNotification = highestPriority;
        notificationTimeLeft = currentNotification.screenTime;

        AddChild(currentNotification);

        fieldNotificationOnScreenEvent?.Invoke();
    }

    private void popNotification() {
        if (!hasNotificationOnScreen) { return; }

        removeNotification(currentNotification);
    }

    private bool tryPopCurrentFromScreen() {
        if (currentNotification != null) {
            RemoveChild(currentNotification);
            currentNotification = null;

            return true;
        }

        return false;
    }

    private bool removeNotification(FieldNotification notification) {
        if (notification == null) { return false; }

        bool removed = notifications.Remove(notification);

        if (!removed) { return false; }
        
        if (notification == currentNotification) {
            notificationTimeLeft = 0.0f;
            currentNotification = null;
        }
        
        notification.QueueFree();
        
        updateNotifications();

        return true;
    }
}

public partial class FieldNotifications {
    public const string FIELD_NOTIFICATION_SCENES_DIR = "res://addons/MissionToMarsCommonGodot/scenes/fieldNotifications/";

    public readonly static PackedScene FMSNotConnected =
        ResourceLoader.Load<PackedScene>(FIELD_NOTIFICATION_SCENES_DIR + "field_notification_fms_not_connected.tscn");
    
    public readonly static PackedScene FMSConnectionLostMatchInterrupted =
        ResourceLoader.Load<PackedScene>(FIELD_NOTIFICATION_SCENES_DIR + "field_notification_fms_connection_lost_match_interrupted.tscn");

    public readonly static PackedScene prematch =
        ResourceLoader.Load<PackedScene>(FIELD_NOTIFICATION_SCENES_DIR + "field_notification_prematch.tscn");
    
    public readonly static PackedScene matchInterruptedAndStopped =
        ResourceLoader.Load<PackedScene>(FIELD_NOTIFICATION_SCENES_DIR + "field_notification_match_interrupted_and_stopped.tscn");
    
    public readonly static PackedScene matchOver =
        ResourceLoader.Load<PackedScene>(FIELD_NOTIFICATION_SCENES_DIR + "field_notification_match_over.tscn");
    
    public readonly static PackedScene fieldReset =
        ResourceLoader.Load<PackedScene>(FIELD_NOTIFICATION_SCENES_DIR + "field_notification_field_reset.tscn");
    
    public readonly static PackedScene fieldNotificationBase =
        ResourceLoader.Load<PackedScene>(FIELD_NOTIFICATION_SCENES_DIR + "field_notification_base.tscn");
}

public delegate void FieldNotificationOnScreenEvent();
public delegate void FieldNotificationAllClearedEvent();